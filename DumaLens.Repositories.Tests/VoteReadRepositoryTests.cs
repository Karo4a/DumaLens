using DumaLens.Context.Tests;
using DumaLens.Entities.Contracts.Enums;
using DumaLens.Repositories.Contracts.Enums;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Repositories.ReadRepositories;
using FluentAssertions;
using Xunit;

namespace DumaLens.Repositories.Tests;

/// <summary>
/// Тесты <see cref="VoteReadRepository"/> на базе в памяти (уровень спецификации;
/// полнотекстовый поиск — только PostgreSQL, ADR-1)
/// </summary>
public class VoteReadRepositoryTests : DumaLensContextInMemory
{
    private readonly IVoteReadRepository repository;
    private readonly VoteSearchSeed seed;

    /// <summary>
    /// Конструктор
    /// </summary>
    public VoteReadRepositoryTests()
    {
        repository = new VoteReadRepository(Context);
        seed = new VoteSearchSeed(Context);
    }

    /// <summary>
    /// Без условий и без фильтра hasResults пустые голосования входят в выдачу
    /// </summary>
    [Fact]
    public async Task SearchWithoutConditionsShouldIncludeEmptyVotes()
    {
        // Arrange
        var convocation = await seed.GetOrAddConvocation(8);
        var empty = await seed.AddVote(convocation, "Пустое", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero), hasResults: false);
        var full = await seed.AddVote(convocation, "Полное", new DateTimeOffset(2024, 5, 11, 9, 0, 0, TimeSpan.Zero));

        // Act
        var result = await repository.Search(Spec(), CancellationToken.None);

        // Assert
        result.TotalCount.Should().Be(2);
        result.Items.Select(x => x.Id).Should().BeEquivalentTo(new[] { empty.Id, full.Id });
    }

    /// <summary>
    /// Мягко удалённые голосования не попадают в выдачу
    /// </summary>
    [Fact]
    public async Task SearchShouldExcludeSoftDeletedVotes()
    {
        // Arrange
        var convocation = await seed.GetOrAddConvocation(8);
        await seed.AddVote(convocation, "Удалённое", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero), deletedAt: DateTimeOffset.UtcNow);
        var active = await seed.AddVote(convocation, "Активное", new DateTimeOffset(2024, 5, 11, 9, 0, 0, TimeSpan.Zero));

        // Act
        var result = await repository.Search(Spec(), CancellationToken.None);

        // Assert
        result.TotalCount.Should().Be(1);
        result.Items.Single().Id.Should().Be(active.Id);
    }

    /// <summary>
    /// Комбинация none+voted запрещена контрактом и отклоняется репозиторием
    /// </summary>
    [Fact]
    public async Task SearchNoneVotedCombinationShouldThrow()
    {
        // Arrange
        var spec = Spec();
        spec.FactionConditions =
        [
            new VoteFactionConditionSpec
            {
                FactionId = Guid.NewGuid(),
                Result = VoteResult.None,
                Operator = ComparisonOperator.Gte,
                Threshold = 0m,
                Basis = PercentBasis.Voted,
            },
        ];

        // Act
        var act = () => repository.Search(spec, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    /// <summary>
    /// Пагинация спецификации: страница за пределами первой и общее число до пагинации
    /// </summary>
    [Fact]
    public async Task SearchShouldApplySpecPagination()
    {
        // Arrange
        var convocation = await seed.GetOrAddConvocation(8);
        await seed.AddVote(convocation, "Первое", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero));
        var middle = await seed.AddVote(convocation, "Второе", new DateTimeOffset(2024, 5, 11, 9, 0, 0, TimeSpan.Zero));
        await seed.AddVote(convocation, "Третье", new DateTimeOffset(2024, 5, 12, 9, 0, 0, TimeSpan.Zero));
        var spec = Spec();
        spec.Page = 2;
        spec.PageSize = 1;

        // Act
        var result = await repository.Search(spec, CancellationToken.None);

        // Assert
        result.TotalCount.Should().Be(3);
        result.Items.Single().Id.Should().Be(middle.Id);
    }

    /// <summary>
    /// Мягко удалённая строка отрасли не участвует в фильтре и сводке
    /// </summary>
    [Fact]
    public async Task SearchShouldIgnoreSoftDeletedLegalBranch()
    {
        // Arrange
        var convocation = await seed.GetOrAddConvocation(8);
        var bill = await seed.GetOrAddBill("500091-8");
        await seed.AddVote(convocation, "Отраслевое", new DateTimeOffset(2024, 6, 1, 9, 0, 0, TimeSpan.Zero), bill: bill);
        var branch = await seed.AddLegalBranch(bill, "060.010.070", "060", "Таможенно-тарифное регулирование");
        branch.DeletedAt = DateTimeOffset.UtcNow;
        await Context.SaveChangesAsync();
        var spec = new VoteSearchSpec
        {
            Page = 1,
            PageSize = 20,
            LegalBranch = "060.000.000",
            SummaryTopLevelBranch = true,
        };

        // Act
        var deleted = await repository.Search(spec, CancellationToken.None);

        // Assert
        deleted.TotalCount.Should().Be(0);
        deleted.BranchSummary.Should().BeEmpty();

        // Arrange: строка возвращена из удаления
        branch.DeletedAt = null;
        await Context.SaveChangesAsync();

        // Act
        var active = await repository.Search(spec, CancellationToken.None);

        // Assert
        active.TotalCount.Should().Be(1);
        active.BranchSummary.Should().ContainSingle().Which.TopCode.Should().Be("060");
    }

    /// <summary>
    /// Код верхнего уровня отрасли фильтрует по вычисленному TopCode: путь из одних листов находится
    /// </summary>
    [Fact]
    public async Task SearchLegalBranchTopLevelShouldFilterByTopCode()
    {
        // Arrange
        var convocation = await seed.GetOrAddConvocation(8);
        var billA = await seed.GetOrAddBill("100001-8");
        var billB = await seed.GetOrAddBill("100002-8");
        await seed.AddLegalBranch(billA, "180.020.040", "180", "Статус судей в Российской Федерации");
        await seed.AddLegalBranch(billB, "030.000.000", "030", "Гражданское право");
        var judicial = await seed.AddVote(convocation, "Правосудие", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero), bill: billA);
        await seed.AddVote(convocation, "Гражданское", new DateTimeOffset(2024, 5, 11, 9, 0, 0, TimeSpan.Zero), bill: billB);
        var spec = Spec();
        spec.LegalBranch = "180.000.000";

        // Act
        var result = await repository.Search(spec, CancellationToken.None);

        // Assert
        result.TotalCount.Should().Be(1);
        result.Items.Single().Id.Should().Be(judicial.Id);
    }

    /// <summary>
    /// Полный код фильтрует точным совпадением: в карточке может не быть промежуточных уровней
    /// </summary>
    [Fact]
    public async Task SearchLegalBranchFullCodeShouldMatchExactCodeOnly()
    {
        // Arrange
        var convocation = await seed.GetOrAddConvocation(8);
        var bill = await seed.GetOrAddBill("100003-8");
        await seed.AddLegalBranch(bill, "180.020.040", "180", "Статус судей в Российской Федерации");
        var vote = await seed.AddVote(convocation, "Судьи", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero), bill: bill);
        var exact = Spec();
        exact.LegalBranch = "180.020.040";
        var intermediate = Spec();
        intermediate.LegalBranch = "180.020.000";
        var topLevel = Spec();
        topLevel.LegalBranch = "180.000.000";

        // Act
        var byLeaf = await repository.Search(exact, CancellationToken.None);
        var byIntermediate = await repository.Search(intermediate, CancellationToken.None);
        var bySection = await repository.Search(topLevel, CancellationToken.None);

        // Assert
        byLeaf.Items.Single().Id.Should().Be(vote.Id);
        byIntermediate.TotalCount.Should().Be(0, "промежуточного уровня в карточке нет — догадка не подставляется");
        bySection.Items.Single().Id.Should().Be(vote.Id);
    }

    /// <summary>
    /// Фильтр по тематическому блоку сравнивает TopicId справочника API
    /// </summary>
    [Fact]
    public async Task SearchThematicBlockShouldFilterByTopicId()
    {
        // Arrange
        var convocation = await seed.GetOrAddConvocation(8);
        var economic = await seed.GetOrAddBill("100004-8");
        var defence = await seed.GetOrAddBill("100005-8");
        await seed.AddThematicBlock(economic, 62699, "Экономическая политика");
        await seed.AddThematicBlock(defence, 62702, "Оборона и безопасность");
        var economicVote = await seed.AddVote(convocation, "Экономика", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero), bill: economic);
        await seed.AddVote(convocation, "Оборона", new DateTimeOffset(2024, 5, 11, 9, 0, 0, TimeSpan.Zero), bill: defence);
        var spec = Spec();
        spec.ThematicBlockId = 62699;

        // Act
        var result = await repository.Search(spec, CancellationToken.None);

        // Assert
        result.TotalCount.Should().Be(1);
        result.Items.Single().Id.Should().Be(economicVote.Id);
    }

    /// <summary>
    /// Сводка по разделам считает голосования без дублей по уровням пути; сумма может превышать totalCount
    /// </summary>
    [Fact]
    public async Task SearchBranchSummaryShouldCountDistinctVotesPerTopSection()
    {
        // Arrange
        var convocation = await seed.GetOrAddConvocation(8);
        await seed.GetOrAddClassifierCode("030.000.000", "Гражданское право");
        await seed.GetOrAddClassifierCode("080.000.000", "Финансы");
        var billA = await seed.GetOrAddBill("100006-8");
        var billB = await seed.GetOrAddBill("100007-8");
        await seed.AddLegalBranch(billA, "030.000.000", "030", "Гражданское право");
        await seed.AddLegalBranch(billA, "030.010.000", "030", "Гражданский кодекс");
        await seed.AddLegalBranch(billA, "080.000.000", "080", "Финансы");
        await seed.AddLegalBranch(billB, "030.000.000", "030", "Гражданское право");
        await seed.AddVote(convocation, "Первое", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero), bill: billA);
        await seed.AddVote(convocation, "Второе", new DateTimeOffset(2024, 5, 11, 9, 0, 0, TimeSpan.Zero), bill: billA);
        await seed.AddVote(convocation, "Третье", new DateTimeOffset(2024, 5, 12, 9, 0, 0, TimeSpan.Zero), bill: billB);
        await seed.AddVote(convocation, "Процедурное", new DateTimeOffset(2024, 5, 13, 9, 0, 0, TimeSpan.Zero));
        var spec = Spec();
        spec.SummaryTopLevelBranch = true;

        // Act
        var result = await repository.Search(spec, CancellationToken.None);

        // Assert
        result.TotalCount.Should().Be(4);
        result.BranchSummary.Should().HaveCount(2);
        result.BranchSummary.Should().BeInDescendingOrder(x => x.Count, "сводка читается как рейтинг разделов");
        var civil = result.BranchSummary.Single(x => x.TopCode == "030");
        civil.Count.Should().Be(3, "два уровня одной отрасли не удваивают голосование");
        civil.Title.Should().Be("Гражданское право");
        result.BranchSummary.Single(x => x.TopCode == "080").Count.Should().Be(2);
        result.BranchSummary.Sum(x => x.Count).Should().Be(5).And.BeGreaterThan(result.TotalCount, "отрасль многозначна");
    }

    /// <summary>
    /// Без запрошенной сводки список разделов пуст
    /// </summary>
    [Fact]
    public async Task SearchWithoutSummaryRequestShouldReturnEmptySummary()
    {
        var convocation = await seed.GetOrAddConvocation(8);
        await seed.AddVote(convocation, "Обычное", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero));

        var result = await repository.Search(Spec(), CancellationToken.None);

        result.BranchSummary.Should().BeEmpty();
    }

    /// <summary>
    /// Спецификация без фильтров с пагинацией по умолчанию
    /// </summary>
    private static VoteSearchSpec Spec()
        => new VoteSearchSpec { Page = 1, PageSize = 20 };
}