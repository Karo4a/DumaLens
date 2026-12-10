using AutoMapper;
using DumaLens.Context.Tests;
using DumaLens.Entities;
using DumaLens.Repositories.ReadRepositories;
using DumaLens.Repositories.WriteRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;
using DumaLens.Services.Infrastructure;
using DumaLens.Services.Search;
using DumaLens.Services.Tags;
using DumaLens.Services.Tests.Infrastructure;
using DumaLens.Services.Workspace;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using System.Text;
using System.Text.Json;
using Xunit;

namespace DumaLens.Services.Tests;

/// <summary>
/// Тесты экспертной важности, сохранённых запросов, коллекций и экспорта (Э12, ФТ-50–ФТ-55, ФТ-62)
/// </summary>
public sealed class WorkspaceServicesTests : DumaLensContextInMemory
{
    private readonly VoteSearchSeed seed;
    private readonly TestDateTimeProvider clock = new(new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero));
    private readonly IBillImportanceService importanceService;
    private readonly ISavedQueryService savedQueryService;
    private readonly ICollectionService collectionService;
    private readonly IVoteSearchService searchService;
    private readonly IExportService exportService;
    private readonly CurrentUserModel moderator = new() { UserId = Guid.NewGuid(), Role = "Moderator" };

    /// <summary>
    /// Конструктор: реальные репозитории и сервисы поверх InMemory-контекста
    /// </summary>
    public WorkspaceServicesTests()
    {
        var mapper = new MapperConfiguration(profile => profile.AddProfile<ServiceProfile>()).CreateMapper();
        var validateService = new ValidateService();
        var billRead = new BillReadRepository(Context);
        var importanceRead = new BillImportanceReadRepository(Context);
        var importanceWrite = new BillImportanceWriteRepository(Context, clock);
        var tagRead = new TagReadRepository(Context);
        var audit = new AuditService(new AuditEntryWriteRepository(Context, clock), tagRead, clock, mapper);
        importanceService = new BillImportanceService(validateService, billRead, importanceRead, importanceWrite, audit, UnitOfWork, clock);
        savedQueryService = new SavedQueryService(
            validateService,
            new SavedQueryReadRepository(Context),
            new SavedQueryWriteRepository(Context, clock),
            UnitOfWork);
        var voteRead = new VoteReadRepository(Context);
        collectionService = new CollectionService(
            validateService,
            new CollectionReadRepository(Context),
            new CollectionWriteRepository(Context, clock),
            new CollectionItemWriteRepository(Context, clock),
            voteRead,
            billRead,
            UnitOfWork);
        searchService = new VoteSearchService(
            validateService,
            voteRead,
            new ConvocationReadRepository(Context),
            billRead,
            new FactionReadRepository(Context),
            tagRead,
            mapper);
        exportService = new ExportService(searchService, collectionService, new ExportOptions { MaxRows = 100 }, clock);
        seed = new VoteSearchSeed(Context);
    }

    /// <summary>
    /// Неизвестный законопроект — 404; существующий без оценки возвращает пустую оценку
    /// </summary>
    [Fact]
    public async Task GetImportanceShouldReturnEmptyForUnassessedBill()
    {
        var bill = await seed.GetOrAddBill("1300001-8");

        var result = await importanceService.Get(bill.Number, CancellationToken.None);

        result.BillNumber.Should().Be(bill.Number);
        result.ExpertScore.Should().BeNull();
        await FluentActions.Awaiting(() => importanceService.Get("999999-8", CancellationToken.None))
            .Should().ThrowAsync<DumaLensNotFoundException>();
    }

    /// <summary>
    /// Границы 0 и 10 допустимы; оценка вне диапазона, некратная 0,5 и без обоснования — ошибка валидации
    /// </summary>
    [Fact]
    public async Task SetImportanceShouldValidateRangeStepAndJustification()
    {
        var bill = await seed.GetOrAddBill("1300002-8");

        foreach (var invalid in new[]
        {
            new SetImportanceModel { Score = -0.5m, Justification = "Обоснование", MethodologyVersion = "expert-v1" },
            new SetImportanceModel { Score = 10.5m, Justification = "Обоснование", MethodologyVersion = "expert-v1" },
            new SetImportanceModel { Score = 7.3m, Justification = "Обоснование", MethodologyVersion = "expert-v1" },
            new SetImportanceModel { Score = 5m, Justification = " ", MethodologyVersion = "expert-v1" },
            new SetImportanceModel { Score = 5m, Justification = "Обоснование", MethodologyVersion = "" },
        })
        {
            await FluentActions.Awaiting(() => importanceService.Set(bill.Number, invalid, moderator, CancellationToken.None))
                .Should().ThrowAsync<DumaLensValidationException>();
        }

        (await importanceService.Set(bill.Number, new SetImportanceModel { Score = 0m, Justification = "Низкая", MethodologyVersion = "expert-v1" }, moderator, CancellationToken.None))
            .ExpertScore.Should().Be(0m);
        (await importanceService.Set(bill.Number, new SetImportanceModel { Score = 10m, Justification = "Высшая", MethodologyVersion = "expert-v1" }, moderator, CancellationToken.None))
            .ExpertScore.Should().Be(10m);
    }

    /// <summary>
    /// Одна активная оценка на законопроект: пересмотр обновляет строку, прежнее значение остаётся в аудите
    /// </summary>
    [Fact]
    public async Task SetImportanceShouldKeepSingleActiveRowAndAuditRevisions()
    {
        var bill = await seed.GetOrAddBill("1300003-8");
        var first = await importanceService.Set(bill.Number, new SetImportanceModel { Score = 5m, Justification = "Первая оценка", MethodologyVersion = "expert-v1" }, moderator, CancellationToken.None);
        var createdAt = first.ExpertAssessedAt!.Value;
        clock.Time = clock.Time.AddHours(1);

        var second = await importanceService.Set(bill.Number, new SetImportanceModel { Score = 7.5m, Justification = "Пересмотр", MethodologyVersion = "expert-v2" }, moderator, CancellationToken.None);

        second.ExpertScore.Should().Be(7.5m);
        second.ExpertJustification.Should().Be("Пересмотр");
        second.MethodologyVersion.Should().Be("expert-v2");
        second.ExpertAssessedAt.Should().BeAfter(createdAt);
        (await Context.Set<BillImportance>().AsNoTracking().CountAsync()).Should().Be(1, "активная оценка одна: пересмотр обновляет строку");
        var audits = await Context.Set<AuditEntry>().AsNoTracking().OrderBy(x => x.CreatedAt).ToListAsync();
        audits.Should().HaveCount(2);
        audits[0].Action.Should().Be("importance.set");
        audits[0].UserId.Should().Be(moderator.UserId);
        audits[1].BeforeJson.Should().Contain("5");
        audits[1].AfterJson.Should().Contain("7.5");
        audits[1].Reason.Should().Be("Пересмотр");
    }

    /// <summary>
    /// Сохранённые запросы приватны: чужие не видны, не изменяются и не удаляются; имена уникальны у владельца
    /// </summary>
    [Fact]
    public async Task SavedQueriesShouldBePrivateAndUnique()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var created = await savedQueryService.Create(new CreateSavedQueryModel
        {
            Name = "Алкоголь VIII",
            QueryString = "/search?q=%D0%B0%D0%BB%D0%BA%D0%BE%D0%B3%D0%BE%D0%BB%D1%8C&convocation=8",
        }, owner, CancellationToken.None);

        (await savedQueryService.GetList(owner, CancellationToken.None)).Should().ContainSingle().Which.Id.Should().Be(created.Id);
        (await savedQueryService.GetList(other, CancellationToken.None)).Should().BeEmpty();
        await FluentActions.Awaiting(() => savedQueryService.Update(created.Id,
                new UpdateSavedQueryModel { Name = "Чужое", QueryString = "/search?q=x" }, other, CancellationToken.None))
            .Should().ThrowAsync<DumaLensNotFoundException>();
        await FluentActions.Awaiting(() => savedQueryService.Delete(created.Id, other, CancellationToken.None))
            .Should().ThrowAsync<DumaLensNotFoundException>();
        await FluentActions.Awaiting(() => savedQueryService.Create(
                new CreateSavedQueryModel { Name = "Алкоголь VIII", QueryString = "/search?q=x" }, owner, CancellationToken.None))
            .Should().ThrowAsync<DumaLensDuplicateException>();
        foreach (var invalidUrl in new[] { "//evil.example/search", "/admin/users", "/search/../admin", "/\\evil.example", "search?q=x" })
        {
            await FluentActions.Awaiting(() => savedQueryService.Create(
                    new CreateSavedQueryModel { Name = $"Внешняя ссылка {invalidUrl}", QueryString = invalidUrl }, owner, CancellationToken.None))
                .Should().ThrowAsync<DumaLensValidationException>("сохранённый запрос — относительная ссылка на /search");
        }

        var updated = await savedQueryService.Update(created.Id,
            new UpdateSavedQueryModel { Name = "Алкоголь VIII (новое)", QueryString = "/search?q=%D1%88%D1%82%D1%80%D0%B0%D1%84" }, owner, CancellationToken.None);
        updated.Name.Should().Be("Алкоголь VIII (новое)");
        await savedQueryService.Delete(created.Id, owner, CancellationToken.None);
        (await savedQueryService.GetList(owner, CancellationToken.None)).Should().BeEmpty();
        await savedQueryService.Create(new CreateSavedQueryModel { Name = "Алкоголь VIII (новое)", QueryString = "/search" }, owner, CancellationToken.None);
    }

    /// <summary>
    /// Коллекции приватны, элементы двух типов преобразуются в карточки, повторное добавление не создаёт дубль
    /// </summary>
    [Fact]
    public async Task CollectionsShouldBePrivateAndResolveItems()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var convocation = await seed.GetOrAddConvocation(8);
        var bill = await seed.GetOrAddBill("1300004-8");
        var vote = await seed.AddVote(convocation, "Голосование в коллекции", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero), bill: bill);
        await Context.Set<BillImportance>().AddAsync(new BillImportance
        {
            BillId = bill.Id,
            ExpertScore = 8m,
            ExpertJustification = "Значимо",
            ExpertAssessedBy = moderator.UserId,
            ExpertAssessedAt = clock.UtcNow(),
            MethodologyVersion = "expert-v1",
            CreatedAt = clock.UtcNow(),
            UpdatedAt = clock.UtcNow(),
        });
        await Context.SaveChangesAsync();
        var collection = await collectionService.Create(new CreateCollectionModel { Name = "Моя коллекция", Description = "Описание" }, owner, CancellationToken.None);

        var firstAdd = await collectionService.AddItem(collection.Id, new AddCollectionItemModel { ItemType = "vote", ItemKey = vote.SiteId.ToString() }, owner, CancellationToken.None);
        firstAdd.Created.Should().BeTrue();
        (await collectionService.AddItem(collection.Id, new AddCollectionItemModel { ItemType = "bill", ItemKey = bill.Number }, owner, CancellationToken.None))
            .Created.Should().BeTrue();
        var duplicateAdd = await collectionService.AddItem(collection.Id, new AddCollectionItemModel { ItemType = "vote", ItemKey = vote.SiteId.ToString() }, owner, CancellationToken.None);
        duplicateAdd.Created.Should().BeFalse("повторное добавление идемпотентно");

        var voteItem = firstAdd.Item;
        voteItem.Title.Should().Be("Голосование в коллекции");
        voteItem.ExpertScore.Should().Be(8m);
        var detail = await collectionService.Get(collection.Id, owner, CancellationToken.None);
        detail.Items.Should().HaveCount(2, "повторное добавление идемпотентно");
        detail.VoteCount.Should().Be(1);
        detail.BillCount.Should().Be(1);

        await FluentActions.Awaiting(() => collectionService.Get(collection.Id, other, CancellationToken.None))
            .Should().ThrowAsync<DumaLensNotFoundException>();
        await FluentActions.Awaiting(() => collectionService.Update(collection.Id,
                new UpdateCollectionModel { Name = "Чужая" }, other, CancellationToken.None))
            .Should().ThrowAsync<DumaLensNotFoundException>();
        await FluentActions.Awaiting(() => collectionService.Delete(collection.Id, other, CancellationToken.None))
            .Should().ThrowAsync<DumaLensNotFoundException>();
        await FluentActions.Awaiting(() => collectionService.RemoveItem(collection.Id, "vote", vote.SiteId.ToString(), other, CancellationToken.None))
            .Should().ThrowAsync<DumaLensNotFoundException>();
        await FluentActions.Awaiting(() => collectionService.AddItem(collection.Id,
                new AddCollectionItemModel { ItemType = "bill", ItemKey = "999999-8" }, owner, CancellationToken.None))
            .Should().ThrowAsync<DumaLensNotFoundException>();
        await FluentActions.Awaiting(() => collectionService.AddItem(collection.Id,
                new AddCollectionItemModel { ItemType = "unknown", ItemKey = "x" }, owner, CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
    }

    /// <summary>
    /// Экспорт выборки и коллекции в CSV/JSON: файл пишется потоком порциями, лимит строк — ошибка валидации
    /// </summary>
    [Fact]
    public async Task ExportShouldProduceCsvAndJsonAndEnforceLimit()
    {
        var owner = Guid.NewGuid();
        var convocation = await seed.GetOrAddConvocation(8);
        var bill = await seed.GetOrAddBill("1300005-8");
        var first = await seed.AddVote(convocation, "Первое голосование", new DateTimeOffset(2024, 5, 10, 9, 0, 0, TimeSpan.Zero), bill: bill, acceptCount: 10);
        await seed.AddVote(convocation, "Второе голосование", new DateTimeOffset(2024, 5, 11, 9, 0, 0, TimeSpan.Zero), acceptCount: 20);
        await Context.Set<BillImportance>().AddAsync(new BillImportance
        {
            BillId = bill.Id,
            ExpertScore = 6.5m,
            ExpertJustification = "Средняя значимость",
            ExpertAssessedBy = moderator.UserId,
            ExpertAssessedAt = clock.UtcNow(),
            MethodologyVersion = "expert-v1",
            CreatedAt = clock.UtcNow(),
            UpdatedAt = clock.UtcNow(),
        });
        await Context.SaveChangesAsync();
        var collection = await collectionService.Create(new CreateCollectionModel { Name = "Экспорт" }, owner, CancellationToken.None);
        await collectionService.AddItem(collection.Id, new AddCollectionItemModel { ItemType = "vote", ItemKey = first.SiteId.ToString() }, owner, CancellationToken.None);

        // Экспорт поиска пишется в поток порциями: файл не собирается в памяти целиком
        var csvPlan = await exportService.PrepareSearchExport(new VoteSearchQueryModel(), "csv", CancellationToken.None);
        csvPlan.FileName.Should().StartWith("votes-").And.EndWith(".csv");
        csvPlan.ContentType.Should().Be("text/csv; charset=utf-8");
        csvPlan.TotalCount.Should().Be(2, "размер выборки известен до записи файла");
        using var csvStream = new MemoryStream();
        await exportService.WriteSearchExport(csvPlan, csvStream, CancellationToken.None);
        var csvBytes = csvStream.ToArray();
        csvBytes.Take(3).Should().Equal(Encoding.UTF8.GetPreamble());
        var csvText = Encoding.UTF8.GetString(csvBytes);
        csvText.Should().Contain("Экспертная важность").And.Contain("Теги").And.Contain("Первое голосование").And.Contain("6.5");

        var jsonPlan = await exportService.PrepareSearchExport(new VoteSearchQueryModel(), "json", CancellationToken.None);
        using var jsonStream = new MemoryStream();
        await exportService.WriteSearchExport(jsonPlan, jsonStream, CancellationToken.None);
        using var document = JsonDocument.Parse(jsonStream.ToArray());
        document.RootElement.GetArrayLength().Should().Be(2);
        document.RootElement[0].GetProperty("title").GetString().Should().Be("Второе голосование");
        document.RootElement[0].GetProperty("tags").ValueKind.Should().Be(JsonValueKind.Array);
        document.RootElement[0].GetProperty("factionStats").ValueKind.Should().Be(JsonValueKind.Array);

        // Порции читаются по номеру страницы: вторая порция начинается со следующей строки выборки
        var firstChunk = await searchService.ExportChunk(csvPlan, 1, 1, CancellationToken.None);
        var secondChunk = await searchService.ExportChunk(csvPlan, 2, 1, CancellationToken.None);
        firstChunk.Should().ContainSingle().Which.Title.Should().Be("Второе голосование");
        secondChunk.Should().ContainSingle().Which.Title.Should().Be("Первое голосование");

        // Разбиение на порции не меняет файл: CSV совпадает побайтно, JSON — по составу строк
        IExportService chunked = new ExportService(
            searchService,
            collectionService,
            new ExportOptions { MaxRows = 100, ChunkSize = 1 },
            clock);
        var chunkedPlan = await chunked.PrepareSearchExport(new VoteSearchQueryModel(), "csv", CancellationToken.None);
        using var chunkedCsv = new MemoryStream();
        await chunked.WriteSearchExport(chunkedPlan, chunkedCsv, CancellationToken.None);
        Encoding.UTF8.GetString(chunkedCsv.ToArray()).Should().Be(csvText);

        var chunkedJsonPlan = await chunked.PrepareSearchExport(new VoteSearchQueryModel(), "json", CancellationToken.None);
        using var chunkedJson = new MemoryStream();
        await chunked.WriteSearchExport(chunkedJsonPlan, chunkedJson, CancellationToken.None);
        using var chunkedDocument = JsonDocument.Parse(chunkedJson.ToArray());
        chunkedDocument.RootElement.GetArrayLength().Should().Be(2, "порции склеиваются в один массив без дублей и потерь");
        chunkedDocument.RootElement[1].GetProperty("title").GetString().Should().Be("Первое голосование");

        var collectionCsv = await exportService.ExportCollection(collection.Id, "csv", owner, CancellationToken.None);
        Encoding.UTF8.GetString(collectionCsv.Content).Should().Contain("Первое голосование");
        var collectionJson = await exportService.ExportCollection(collection.Id, "json", owner, CancellationToken.None);
        using var collectionDocument = JsonDocument.Parse(collectionJson.Content);
        collectionDocument.RootElement[0].GetProperty("itemType").GetString().Should().Be("vote");
        await FluentActions.Awaiting(() => exportService.ExportCollection(collection.Id, "csv", Guid.NewGuid(), CancellationToken.None))
            .Should().ThrowAsync<DumaLensNotFoundException>();
        await FluentActions.Awaiting(() => exportService.PrepareSearchExport(new VoteSearchQueryModel(), "xml", CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
        // План, собранный в обход подготовки, при записи всё равно проверяет формат
        var brokenPlan = await exportService.PrepareSearchExport(new VoteSearchQueryModel(), "csv", CancellationToken.None);
        brokenPlan.Format = "xml";
        await FluentActions.Awaiting(() => exportService.WriteSearchExport(brokenPlan, Stream.Null, CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();

        // Лимит строк проверяется при подготовке: до записи тела ответа клиент получает 422
        IExportService limited = new ExportService(searchService, collectionService, new ExportOptions { MaxRows = 1 }, clock);
        await FluentActions.Awaiting(() => limited.PrepareSearchExport(new VoteSearchQueryModel(), "csv", CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
    }
}