using AutoMapper;
using DumaLens.Context.Tests;
using DumaLens.Entities;
using DumaLens.Entities.Contracts.Enums;
using DumaLens.Repositories;
using DumaLens.Repositories.ReadRepositories;
using DumaLens.Repositories.WriteRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;
using DumaLens.Services.Infrastructure;
using DumaLens.Services.Tags;
using DumaLens.Services.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DumaLens.Services.Tests;

/// <summary>
/// Тесты редакционных тегов: видимость, статусы привязок, объединение, аудит и автоприменение правил
/// </summary>
public class TagModerationServiceTests : DumaLensContextInMemory
{
    private readonly IMapper mapper;
    private readonly TestDateTimeProvider dateTimeProvider = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    private readonly TagReadRepository tagReadRepository;
    private readonly TagWriteRepository tagWriteRepository;
    private readonly BillTagWriteRepository billTagWriteRepository;
    private readonly VoteTagWriteRepository voteTagWriteRepository;
    private readonly TagRuleWriteRepository tagRuleWriteRepository;
    private readonly AuditService auditService;
    private readonly ITagModerationService moderationService;
    private readonly ITagRuleService ruleService;
    private readonly CurrentUserModel moderator = new() { UserId = Guid.NewGuid(), Role = "Moderator" };

    /// <summary>
    /// Конструктор: реальные репозитории и сервисы поверх InMemory-контекста
    /// </summary>
    public TagModerationServiceTests()
    {
        mapper = new MapperConfiguration(configuration => configuration.AddProfile<ServiceProfile>()).CreateMapper();
        tagReadRepository = new TagReadRepository(Context);
        tagWriteRepository = new TagWriteRepository(Context, dateTimeProvider);
        billTagWriteRepository = new BillTagWriteRepository(Context, dateTimeProvider);
        voteTagWriteRepository = new VoteTagWriteRepository(Context, dateTimeProvider);
        tagRuleWriteRepository = new TagRuleWriteRepository(Context, dateTimeProvider);
        var auditWriteRepository = new AuditEntryWriteRepository(Context, dateTimeProvider);
        auditService = new AuditService(auditWriteRepository, tagReadRepository, dateTimeProvider, mapper);
        var validateService = new ValidateService();
        moderationService = new TagModerationService(
            validateService,
            tagReadRepository,
            tagWriteRepository,
            billTagWriteRepository,
            voteTagWriteRepository,
            tagRuleWriteRepository,
            new BillReadRepository(Context),
            auditService,
            UnitOfWork,
            dateTimeProvider,
            mapper);
        ruleService = new TagRuleService(
            validateService,
            tagReadRepository,
            tagRuleWriteRepository,
            billTagWriteRepository,
            auditService,
            UnitOfWork,
            dateTimeProvider,
            mapper);
    }

    /// <summary>
    /// Публичный справочник: pending/archived не видны, approved-тег public с наследованием голосований
    /// </summary>
    [Fact]
    public async Task PublicTagsShouldHidePendingAndInactiveTags()
    {
        // Arrange
        var tag = await AddTag("fines");
        var archived = await AddTag("prohibitions", status: TagStatus.Archived);
        var bill = await AddBill("1000001-8");
        var vote = await AddVote(bill, "О штрафах", 1);
        await AddBillBinding(bill, tag, TagBindingStatus.Pending);
        await AddBillBinding(bill, archived, TagBindingStatus.Approved);
        await SaveChanges();

        // Act
        var pendingOnly = await GetPublicTags();

        // Assert
        pendingOnly.Should().BeEmpty("pending-привязка не публикуется");

        // Arrange
        var pending = await Context.Set<BillTag>().SingleAsync(x => x.BillId == bill.Id && x.TagId == tag.Id);
        pending.Status = TagBindingStatus.Approved;
        await SaveChanges();

        // Act
        var published = await GetPublicTags();

        // Assert
        published.Should().ContainSingle();
        published.Single().Slug.Should().Be("fines");
        published.Single().BillCount.Should().Be(1);
        published.Single().VoteCount.Should().Be(1, "голосование наследует тег законопроекта");
        vote.BillId.Should().Be(bill.Id);
    }

    /// <summary>
    /// Объединение копирует привязки без дублей, старый тег получает merged, история сохраняется
    /// </summary>
    [Fact]
    public async Task MergeShouldCopyBindingsWithoutDuplicates()
    {
        // Arrange
        var source = await AddTag("fines");
        var target = await AddTag("prohibitions");
        var bill = await AddBill("1000002-8");
        var vote = await AddVote(bill, "О штрафах и запретах", 2);
        await AddBillBinding(bill, source, TagBindingStatus.Approved);
        await AddVoteBinding(vote, source, TagBindingStatus.Approved);
        var duplicateBill = await AddBill("1000003-8");
        await AddBillBinding(duplicateBill, source, TagBindingStatus.Approved);
        await AddBillBinding(duplicateBill, target, TagBindingStatus.Rejected);
        await SaveChanges();

        // Act
        var result = await moderationService.Merge(
            source.Id,
            new TagMergeModel { TargetId = target.Id, Reason = "Дубликат" },
            moderator,
            CancellationToken.None);

        // Assert
        result.Status.Should().Be("merged");
        result.MergedIntoTagId.Should().Be(target.Id);
        var billBindings = await Context.Set<BillTag>().AsNoTracking().Where(x => x.TagId == target.Id).ToListAsync();
        billBindings.Should().HaveCount(2, "привязки скопированы, дубликат по ключу схлопнут");
        billBindings.Single(x => x.BillId == bill.Id).Status.Should().Be(TagBindingStatus.Approved);
        billBindings.Single(x => x.BillId == duplicateBill.Id).Status.Should().Be(TagBindingStatus.Approved, "подтверждение источника старше отказа цели: approved > pending > rejected");
        (await Context.Set<VoteTag>().AsNoTracking().CountAsync(x => x.TagId == target.Id)).Should().Be(1);
        (await Context.Set<BillTag>().AsNoTracking().CountAsync(x => x.TagId == source.Id)).Should().Be(2, "история старого тега сохраняется");
        (await Context.Set<AuditEntry>().AsNoTracking().CountAsync(x => x.Action == "tag.merge")).Should().Be(1);
    }

    /// <summary>
    /// Подтверждение привязки: статус approved, ревьюер, запись аудита, публикация тега
    /// </summary>
    [Fact]
    public async Task ApproveShouldSetReviewerAndWriteAudit()
    {
        // Arrange
        var tag = await AddTag("fines");
        var bill = await AddBill("1000004-8");
        await AddBillBinding(bill, tag, TagBindingStatus.Pending);
        await SaveChanges();

        // Act
        await moderationService.ApproveBinding(
            new TagBindingDecisionModel { EntityId = bill.Id, EntityType = "bill", TagId = tag.Id },
            moderator,
            CancellationToken.None);

        // Assert
        var binding = await Context.Set<BillTag>().AsNoTracking().SingleAsync();
        binding.Status.Should().Be(TagBindingStatus.Approved);
        binding.ReviewedBy.Should().Be(moderator.UserId);
        binding.ReviewedAt.Should().NotBeNull();
        var audit = await Context.Set<AuditEntry>().AsNoTracking().SingleAsync();
        audit.Action.Should().Be("tag.approve");
        audit.UserId.Should().Be(moderator.UserId);
        (await GetPublicTags()).Should().ContainSingle();
    }

    /// <summary>
    /// Отклонение без причины запрещено; с причиной — rejected и запись аудита
    /// </summary>
    [Fact]
    public async Task RejectShouldRequireReason()
    {
        // Arrange
        var tag = await AddTag("fines");
        var bill = await AddBill("1000005-8");
        await AddBillBinding(bill, tag, TagBindingStatus.Pending);
        await SaveChanges();
        var withoutReason = new TagBindingDecisionModel { EntityId = bill.Id, EntityType = "bill", TagId = tag.Id };

        // Act / Assert
        await FluentActions.Awaiting(() => moderationService.RejectBinding(withoutReason, moderator, CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();

        await moderationService.RejectBinding(
            new TagBindingDecisionModel { EntityId = bill.Id, EntityType = "bill", TagId = tag.Id, Reason = "Ложное срабатывание" },
            moderator,
            CancellationToken.None);

        var binding = await Context.Set<BillTag>().AsNoTracking().SingleAsync();
        binding.Status.Should().Be(TagBindingStatus.Rejected);
        (await Context.Set<AuditEntry>().AsNoTracking().CountAsync(x => x.Action == "tag.reject")).Should().Be(1);
    }

    /// <summary>
    /// Применение создаёт только pending и идемпотентно; правило экспериментального тега разрешено и даёт pending
    /// </summary>
    [Fact]
    public async Task ApplyRulesShouldBeIdempotentAndCreatePendingForExperimentalTag()
    {
        // Arrange
        var tag = await AddTag("fines");
        var experimental = await AddTag("migration", isExperimental: true);
        var bill = await AddBill("1000006-8");
        await AddVote(bill, "О внесении изменений: штраф за нарушение", 3);
        var rule = await AddRule(tag, "(?<![а-яё])штраф");
        await SaveChanges();

        // Act
        var first = await ruleService.Apply(new ApplyTagRulesModel { DryRun = false, MaxBills = 100 }, null, CancellationToken.None);
        var second = await ruleService.Apply(new ApplyTagRulesModel { DryRun = false, MaxBills = 100 }, null, CancellationToken.None);

        // Assert
        first.CreatedBindings.Should().Be(1);
        second.CreatedBindings.Should().Be(0);
        second.SkippedBindings.Should().Be(1);
        var binding = await Context.Set<BillTag>().AsNoTracking().SingleAsync(x => x.TagId == tag.Id);
        binding.Status.Should().Be(TagBindingStatus.Pending);
        binding.Source.Should().Be(TagBindingSource.AutoKeyword);
        binding.Justification.Should().Contain(rule.Pattern);
        binding.Confidence.Should().NotBeNull("уверенность считается по числу правил и фокус-части");
        binding.EvidenceCount.Should().Be(1);

        // Act — правило экспериментального тега разрешено
        await ruleService.Create(
            new CreateTagRuleModel { TagSlug = "migration", Pattern = "(?<![а-яё])штраф", Field = "Title", Enabled = true, Weight = 1.0m },
            moderator,
            CancellationToken.None);
        var third = await ruleService.Apply(new ApplyTagRulesModel { DryRun = false, MaxBills = 100 }, null, CancellationToken.None);

        // Assert — привязка экспериментального тега остаётся pending и не автоутверждается
        third.CreatedBindings.Should().Be(1);
        var experimentalBinding = await Context.Set<BillTag>().AsNoTracking().SingleAsync(x => x.TagId == experimental.Id);
        experimentalBinding.Status.Should().Be(TagBindingStatus.Pending);
        experimentalBinding.Source.Should().Be(TagBindingSource.AutoKeyword);
    }

    /// <summary>
    /// Resync снимает автоматические привязки с исчезнувшим доказательством, ручные не трогает
    /// </summary>
    [Fact]
    public async Task ResyncShouldRejectAutoBindingWithoutEvidence()
    {
        // Arrange
        var tag = await AddTag("fines");
        var manualTag = await AddTag("prohibitions");
        var bill = await AddBill("1000009-8");
        var manualBill = await AddBill("1000010-8");
        await AddVote(bill, "Об увеличении штрафов", 9);
        var rule = await AddRule(tag, "(?<![а-яё])штраф");
        await AddBillBinding(manualBill, manualTag, TagBindingStatus.Approved);
        await SaveChanges();
        var initial = await ruleService.Apply(new ApplyTagRulesModel { DryRun = false, MaxBills = 100 }, null, CancellationToken.None);
        initial.CreatedBindings.Should().Be(1, "первый прогон создаёт привязку");

        // Act — правило перестало совпадать, включаем resync
        var stored = await Context.Set<TagRule>().SingleAsync(x => x.Id == rule.Id);
        stored.Pattern = "(?<![а-яё])конфискац";
        await SaveChanges();
        var result = await ruleService.Apply(new ApplyTagRulesModel { DryRun = false, MaxBills = 100, Resync = true }, null, CancellationToken.None);

        // Assert
        result.ResyncedBindings.Should().Be(1);
        var binding = await Context.Set<BillTag>().AsNoTracking().SingleAsync(x => x.TagId == tag.Id && x.BillId == bill.Id);
        binding.Status.Should().Be(TagBindingStatus.Rejected);
        binding.Justification.Should().Contain("правило изменено");
        var manual = await Context.Set<BillTag>().AsNoTracking().SingleAsync(x => x.TagId == manualTag.Id);
        manual.Status.Should().Be(TagBindingStatus.Approved, "ручная привязка не снимается");
    }

    /// <summary>
    /// Ручная привязка Модератора создаёт approved с аудитом, тег публикуется
    /// </summary>
    [Fact]
    public async Task ManualAttachShouldCreateApprovedBinding()
    {
        // Arrange
        var tag = await AddTag("fines");
        var bill = await AddBill("1000007-8");
        await SaveChanges();

        // Act
        await moderationService.AttachToBill(
            "1000007-8",
            new ManualTagModel { Slug = "fines", Justification = "Ручная разметка" },
            moderator,
            CancellationToken.None);

        // Assert
        var binding = await Context.Set<BillTag>().AsNoTracking().SingleAsync();
        binding.Status.Should().Be(TagBindingStatus.Approved);
        binding.Source.Should().Be(TagBindingSource.Manual);
        binding.AssignedBy.Should().Be(moderator.UserId);
        (await Context.Set<AuditEntry>().AsNoTracking().CountAsync(x => x.Action == "tag.attach")).Should().Be(1);
        (await GetPublicTags()).Should().ContainSingle();
        tag.Status.Should().Be(TagStatus.Active);
    }

    /// <summary>
    /// Правила merged- и архивного тега не гасятся: их не применяет фильтр по статусу тега,
    /// а поля правила (исключение, окно, вес) сохраняются
    /// </summary>
    [Fact]
    public async Task MergedTagRulesShouldStayEnabledAndKeepConditions()
    {
        // Arrange
        var source = await AddTag("fines");
        var target = await AddTag("prohibitions");
        var bill = await AddBill("1000008-8");
        await AddVote(bill, "О штрафах", 8);
        var rule = await AddRule(source, "(?<![а-яё])штраф", exclude: "(?<![а-яё])конфискац", weight: 0.8m, window: 2, context: ["увеличен"]);
        await SaveChanges();

        // Act
        await moderationService.Merge(
            source.Id,
            new TagMergeModel { TargetId = target.Id, Reason = "Дубликат" },
            moderator,
            CancellationToken.None);
        var apply = await ruleService.Apply(new ApplyTagRulesModel { DryRun = false, MaxBills = 100 }, null, CancellationToken.None);

        // Assert
        var stored = await Context.Set<TagRule>().AsNoTracking().SingleAsync(x => x.Id == rule.Id);
        stored.Enabled.Should().BeTrue("правила неактивного тега не гасятся");
        stored.ExcludePattern.Should().Be("(?<![а-яё])конфискац");
        stored.Weight.Should().Be(0.8m);
        stored.ContextWindow.Should().Be(2);
        stored.ContextStems.Should().BeEquivalentTo("увеличен");
        apply.CreatedBindings.Should().Be(0);
        (await Context.Set<BillTag>().AsNoTracking().CountAsync(x => x.TagId == source.Id)).Should().Be(0);
    }

    /// <summary>
    /// Merged-тег нельзя архивировать: он остаётся историей слияния
    /// </summary>
    [Fact]
    public async Task ArchiveShouldRejectMergedTag()
    {
        // Arrange
        var source = await AddTag("fines");
        var target = await AddTag("prohibitions");
        await SaveChanges();
        await moderationService.Merge(
            source.Id,
            new TagMergeModel { TargetId = target.Id, Reason = "Дубликат" },
            moderator,
            CancellationToken.None);

        // Act / Assert
        await FluentActions.Awaiting(() => moderationService.Archive(
                source.Id,
                new TagArchiveModel { Reason = "Устарел" },
                moderator,
                CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
        (await Context.Set<Tag>().AsNoTracking().SingleAsync(x => x.Id == source.Id)).Status.Should().Be(TagStatus.Merged);
    }

    /// <summary>
    /// Архивный тег не редактируется: переименование разрешено только действующему
    /// </summary>
    [Fact]
    public async Task UpdateShouldRejectArchivedTag()
    {
        // Arrange
        var tag = await AddTag("fines", status: TagStatus.Archived);
        await SaveChanges();

        // Act / Assert
        await FluentActions.Awaiting(() => moderationService.Update(
                tag.Id,
                new UpdateTagModel { Title = "Новое название" },
                moderator,
                CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
        (await Context.Set<Tag>().AsNoTracking().SingleAsync(x => x.Id == tag.Id)).Title.Should().Be("fines");
    }

    /// <summary>
    /// VoteTag — только для голосований без законопроекта: голосование с номером наследует теги
    /// </summary>
    [Fact]
    public async Task AttachToVoteShouldRejectVoteWithBill()
    {
        // Arrange
        await AddTag("fines");
        var bill = await AddBill("1000009-8");
        var vote = await AddVote(bill, "О штрафах", 9);
        await SaveChanges();

        // Act / Assert
        await FluentActions.Awaiting(() => moderationService.AttachToVote(
                vote.SiteId,
                new ManualTagModel { Slug = "fines" },
                moderator,
                CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
        (await Context.Set<VoteTag>().AsNoTracking().CountAsync()).Should().Be(0);
    }

    /// <summary>
    /// Очередь и счётчик pending — только по действующим тегам: строки архива согласовать нельзя
    /// </summary>
    [Fact]
    public async Task QueueShouldHideBindingsOfInactiveTags()
    {
        // Arrange
        var archived = await AddTag("prohibitions", status: TagStatus.Archived);
        var active = await AddTag("fines");
        var bill = await AddBill("1000010-8");
        await AddBillBinding(bill, archived, TagBindingStatus.Pending);
        await AddBillBinding(bill, active, TagBindingStatus.Pending);
        await SaveChanges();

        // Act
        var catalog = await moderationService.GetCatalog(new TagQueueQueryModel { Page = 1, PageSize = 50 }, CancellationToken.None);

        // Assert
        catalog.Queue.Should().ContainSingle(x => x.TagId == active.Id);
        catalog.Queue.Should().NotContain(x => x.TagId == archived.Id);
        catalog.Tags.Single(x => x.Id == archived.Id).PendingCount.Should().Be(0);
        catalog.Tags.Single(x => x.Id == active.Id).PendingCount.Should().Be(1);
    }

    /// <summary>
    /// Очередь модерации: фильтр по тегу до подсчёта и постраничная навигация
    /// </summary>
    [Fact]
    public async Task CatalogQueueShouldFilterAndPage()
    {
        // Arrange
        var fines = await AddTag("fines");
        var taxes = await AddTag("taxes");
        var first = await AddBill("1000011-8");
        var second = await AddBill("1000012-8");
        var other = await AddBill("1000013-8");
        await AddBillBinding(first, fines, TagBindingStatus.Pending);
        await AddBillBinding(second, fines, TagBindingStatus.Pending);
        await AddBillBinding(other, taxes, TagBindingStatus.Pending);
        await SaveChanges();

        // Act
        var page1 = await moderationService.GetCatalog(
            new TagQueueQueryModel { Page = 1, PageSize = 1, TagId = fines.Id },
            CancellationToken.None);
        var page2 = await moderationService.GetCatalog(
            new TagQueueQueryModel { Page = 2, PageSize = 1, TagId = fines.Id },
            CancellationToken.None);
        var votesOnly = await moderationService.GetCatalog(
            new TagQueueQueryModel { Page = 1, PageSize = 10, EntityType = "vote" },
            CancellationToken.None);

        // Assert
        page1.QueueTotalCount.Should().Be(2);
        page1.Queue.Should().ContainSingle().Which.TagId.Should().Be(fines.Id);
        page2.Queue.Should().ContainSingle().Which.TagId.Should().Be(fines.Id);
        votesOnly.QueueTotalCount.Should().Be(0);
        votesOnly.Queue.Should().BeEmpty();
    }

    /// <summary>
    /// Merge переносит подтверждение и уверенность источника на существующую привязку цели
    /// </summary>
    [Fact]
    public async Task MergeShouldCarryApprovedStatusAndConfidence()
    {
        // Arrange
        var source = await AddTag("fines");
        var target = await AddTag("prohibitions");
        var bill = await AddBill("1000021-8");
        await AddBillBinding(bill, source, TagBindingStatus.Approved, confidence: 0.9m, evidenceCount: 2);
        await AddBillBinding(bill, target, TagBindingStatus.Pending);
        await SaveChanges();

        // Act
        await moderationService.Merge(
            source.Id,
            new TagMergeModel { TargetId = target.Id, Reason = "Дубликат" },
            moderator,
            CancellationToken.None);

        // Assert
        var binding = await Context.Set<BillTag>().AsNoTracking().SingleAsync(x => x.TagId == target.Id);
        binding.Status.Should().Be(TagBindingStatus.Approved);
        binding.Confidence.Should().Be(0.9m);
        binding.EvidenceCount.Should().Be(2);
        (await Context.Set<AuditEntry>().AsNoTracking().SingleAsync(x => x.Action == "tag.merge")).AfterJson
            .Should().Contain("UpgradedBindings");
    }

    /// <summary>
    /// Восстановление архивного тега: статус active, правила и привязки не меняются, запись аудита
    /// </summary>
    [Fact]
    public async Task RestoreShouldReturnArchivedTagToActive()
    {
        // Arrange
        var tag = await AddTag("fines", status: TagStatus.Archived);
        var bill = await AddBill("1000022-8");
        await AddBillBinding(bill, tag, TagBindingStatus.Approved);
        var rule = await AddRule(tag, "(?<![а-яё])штраф", weight: 0.8m, exclude: "(?<![а-яё])конфискац");
        await SaveChanges();
        (await GetPublicTags()).Should().BeEmpty("архивный тег вне публичной части");

        // Act
        var result = await moderationService.Restore(
            tag.Id,
            new TagRestoreModel { Reason = "Архивация по ошибке" },
            moderator,
            CancellationToken.None);

        // Assert
        result.Status.Should().Be("active");
        (await Context.Set<Tag>().AsNoTracking().SingleAsync(x => x.Id == tag.Id)).Status.Should().Be(TagStatus.Active);
        var stored = await Context.Set<TagRule>().AsNoTracking().SingleAsync(x => x.Id == rule.Id);
        stored.Enabled.Should().BeTrue();
        stored.Weight.Should().Be(0.8m);
        stored.ExcludePattern.Should().Be("(?<![а-яё])конфискац");
        (await Context.Set<AuditEntry>().AsNoTracking().CountAsync(x => x.Action == "tag.restore")).Should().Be(1);
        (await GetPublicTags()).Should().ContainSingle("привязки и правила не менялись");
    }

    /// <summary>
    /// Объединённый тег не восстанавливается; повторное восстановление действующего — no-op без аудита
    /// </summary>
    [Fact]
    public async Task RestoreShouldRejectMergedTagAndSkipActive()
    {
        // Arrange
        var source = await AddTag("fines");
        var target = await AddTag("prohibitions");
        var active = await AddTag("taxes");
        await SaveChanges();
        await moderationService.Merge(
            source.Id,
            new TagMergeModel { TargetId = target.Id, Reason = "Дубликат" },
            moderator,
            CancellationToken.None);
        var auditBefore = await Context.Set<AuditEntry>().AsNoTracking().CountAsync();

        // Act / Assert — объединённый тег
        await FluentActions.Awaiting(() => moderationService.Restore(
                source.Id,
                new TagRestoreModel { Reason = "Ошибка" },
                moderator,
                CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();

        // Act / Assert — действующий тег
        var result = await moderationService.Restore(
            active.Id,
            new TagRestoreModel { Reason = "Нечего восстанавливать" },
            moderator,
            CancellationToken.None);
        result.Status.Should().Be("active");
        (await Context.Set<AuditEntry>().AsNoTracking().CountAsync()).Should().Be(auditBefore, "no-op не пишет аудит");
    }

    /// <summary>
    /// Resync вместе с ограничением набора правил отклоняется: иначе снимались бы привязки чужих правил
    /// </summary>
    [Fact]
    public async Task ResyncWithRuleSubsetShouldBeRejected()
    {
        // Arrange
        var tag = await AddTag("fines");
        var bill = await AddBill("1000023-8");
        await AddVote(bill, "О штрафах", 23);
        var rule = await AddRule(tag, "(?<![а-яё])штраф");
        await SaveChanges();

        // Act / Assert
        await FluentActions.Awaiting(() => ruleService.Apply(
                new ApplyTagRulesModel { DryRun = false, MaxBills = 100, Resync = true, RuleIds = [rule.Id] },
                null,
                CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
        (await Context.Set<BillTag>().AsNoTracking().CountAsync()).Should().Be(0);
    }

    /// <summary>
    /// Пересчёт по флагу обновляет уверенность и число правил у существующей pending-привязки
    /// </summary>
    [Fact]
    public async Task RecomputeShouldRefreshExistingBindingConfidence()
    {
        // Arrange
        var tag = await AddTag("fines");
        var bill = await AddBill("1000024-8");
        await AddVote(bill, "Об увеличении штрафов", 24);
        await AddRule(tag, "(?<![а-яё])штраф");
        await SaveChanges();
        (await ruleService.Apply(new ApplyTagRulesModel { DryRun = false, MaxBills = 100 }, null, CancellationToken.None))
            .CreatedBindings.Should().Be(1);
        var stored = await Context.Set<BillTag>().SingleAsync();
        stored.Confidence = 0.5m;
        stored.EvidenceCount = 7;
        await SaveChanges();

        // Act
        var result = await ruleService.Apply(new ApplyTagRulesModel { DryRun = false, MaxBills = 100, Recompute = true }, null, CancellationToken.None);

        // Assert
        result.CreatedBindings.Should().Be(0);
        result.RecomputedBindings.Should().Be(1);
        var refreshed = await Context.Set<BillTag>().AsNoTracking().SingleAsync();
        refreshed.Confidence.Should().Be(0.70m);
        refreshed.EvidenceCount.Should().Be(1);
        refreshed.Status.Should().Be(TagBindingStatus.Pending, "пересчёт не меняет статус");
    }

    /// <summary>
    /// Фильтр очереди по источнику принимает токен контракта auto_keyword, неизвестный — 422
    /// </summary>
    [Fact]
    public async Task QueueShouldFilterBySourceToken()
    {
        // Arrange
        var tag = await AddTag("fines");
        var autoBill = await AddBill("1000025-8");
        var manualBill = await AddBill("1000026-8");
        await AddBillBinding(autoBill, tag, TagBindingStatus.Pending, source: TagBindingSource.AutoKeyword, confidence: 0.9m);
        await AddBillBinding(manualBill, tag, TagBindingStatus.Pending);
        await SaveChanges();

        // Act
        var autoOnly = await moderationService.GetCatalog(
            new TagQueueQueryModel { Page = 1, PageSize = 50, Source = "auto_keyword" },
            CancellationToken.None);
        var manualOnly = await moderationService.GetCatalog(
            new TagQueueQueryModel { Page = 1, PageSize = 50, Source = "manual" },
            CancellationToken.None);

        // Assert
        autoOnly.Queue.Should().ContainSingle().Which.EntityId.Should().Be(autoBill.Id);
        manualOnly.Queue.Should().ContainSingle().Which.EntityId.Should().Be(manualBill.Id);

        await FluentActions.Awaiting(() => moderationService.GetCatalog(
                new TagQueueQueryModel { Page = 1, PageSize = 50, Source = "telepathy" },
                CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
    }

    /// <summary>
    /// Период журнала аудита проверяется: начало позже конца — 422
    /// </summary>
    [Fact]
    public async Task AuditShouldRejectInvertedPeriod()
    {
        // Act / Assert
        await FluentActions.Awaiting(() => ((IAuditService)auditService).GetPage(
                new AuditQueryModel { Page = 1, PageSize = 50, From = new DateOnly(2026, 5, 2), To = new DateOnly(2026, 5, 1) },
                CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
    }

    private async Task<IReadOnlyCollection<TagModel>> GetPublicTags()
    {
        ITagService service = new TagService(tagReadRepository, mapper);
        return await service.GetPublicTags(CancellationToken.None);
    }

    private async Task<Tag> AddTag(string slug, TagStatus status = TagStatus.Active, bool isExperimental = false)
    {
        var tag = new Tag
        {
            Id = Guid.NewGuid(),
            Slug = slug,
            Title = slug,
            Aspect = TagAspect.Instrument,
            Status = status,
            IsExperimental = isExperimental,
            CreatedAt = dateTimeProvider.UtcNow(),
            UpdatedAt = dateTimeProvider.UtcNow(),
        };
        Context.Add(tag);
        await Task.CompletedTask;
        return tag;
    }

    private async Task<Bill> AddBill(string number)
    {
        var bill = new Bill
        {
            Id = Guid.NewGuid(),
            Number = number,
            CreatedAt = dateTimeProvider.UtcNow(),
            UpdatedAt = dateTimeProvider.UtcNow(),
        };
        Context.Add(bill);
        await Task.CompletedTask;
        return bill;
    }

    private async Task<Vote> AddVote(Bill bill, string title, long siteId)
    {
        var convocation = await PrepareConvocation();
        var vote = new Vote
        {
            Id = Guid.NewGuid(),
            SiteId = siteId,
            Title = title,
            VotedAt = dateTimeProvider.UtcNow(),
            UtcOffsetMinutes = 180,
            ConvocationId = convocation.Id,
            BillId = bill.Id,
            Stage = VoteStage.FirstReading,
            Outcome = VoteOutcome.Accepted,
            HasResults = true,
            Source = VoteSource.Archive,
            CreatedAt = dateTimeProvider.UtcNow(),
            UpdatedAt = dateTimeProvider.UtcNow(),
        };
        Context.Add(vote);
        await Task.CompletedTask;
        return vote;
    }

    private async Task AddBillBinding(
        Bill bill,
        Tag tag,
        TagBindingStatus status,
        TagBindingSource source = TagBindingSource.Manual,
        decimal? confidence = null,
        int evidenceCount = 0)
    {
        Context.Add(new BillTag
        {
            BillId = bill.Id,
            TagId = tag.Id,
            Status = status,
            Source = source,
            Confidence = confidence,
            EvidenceCount = evidenceCount,
            CreatedAt = dateTimeProvider.UtcNow(),
            UpdatedAt = dateTimeProvider.UtcNow(),
        });
        await Task.CompletedTask;
    }

    private async Task AddVoteBinding(Vote vote, Tag tag, TagBindingStatus status)
    {
        Context.Add(new VoteTag
        {
            VoteId = vote.Id,
            TagId = tag.Id,
            Status = status,
            Source = TagBindingSource.Manual,
            CreatedAt = dateTimeProvider.UtcNow(),
            UpdatedAt = dateTimeProvider.UtcNow(),
        });
        await Task.CompletedTask;
    }

    private async Task<TagRule> AddRule(
        Tag tag,
        string pattern,
        string? exclude = null,
        decimal weight = 1.0m,
        int window = 0,
        string[]? context = null)
    {
        var rule = new TagRule
        {
            Id = Guid.NewGuid(),
            TagId = tag.Id,
            Pattern = pattern,
            ExcludePattern = exclude,
            ContextStems = context,
            Field = "Title",
            Enabled = true,
            ContextWindow = window,
            Weight = weight,
            MethodVersion = "v1.1",
            CreatedAt = dateTimeProvider.UtcNow(),
            UpdatedAt = dateTimeProvider.UtcNow(),
        };
        Context.Add(rule);
        await Task.CompletedTask;
        return rule;
    }

    private async Task SaveChanges() => await UnitOfWork.SaveChangesAsync(CancellationToken.None);
}