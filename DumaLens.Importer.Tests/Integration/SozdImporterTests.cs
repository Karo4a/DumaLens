using DumaLens.Entities;
using DumaLens.Importer.Sozd;
using DumaLens.Importer.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DumaLens.Importer.Tests.Integration;

/// <summary>
/// Интеграционные тесты импорта официальных признаков СОЗД (Э11.0) на локальном сайте-фикстуре:
/// реальные паспортные таблицы карточек, идемпотентность повторного импорта, возобновление по --resume
/// </summary>
/// <remarks>
/// Фикстуры — фрагменты реальных страниц sozd.duma.gov.ru (строки паспортной таблицы сохранены как получены):
/// многоотраслевая карточка 953580-7, отрасль без кода 111764-4 (код определяется по названию раздела),
/// неполный путь и комитет с запятой 1332591-8, две отрасли без тематического блока 732740-6.
/// </remarks>
public sealed class SozdImporterTests
{
    private static readonly string[] Numbers = ["953580-7", "111764-4", "1332591-8", "732740-6"];

    [SkippableFact]
    public async Task Import_LocalFixtures_PersistsOfficialAttributesAndIsIdempotent()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        await using var site = new LocalSiteFixture();
        try
        {
            await SeedBills(database);
            AddRoutes(site);
            await site.StartAsync();

            // Первый прогон: официальные признаки сохранены по всем карточкам
            var first = await RunImport(database.ConnectionString, site.BaseUrl, resume: false);

            first.Imported.Should().Be(4);
            first.Failed.Should().Be(0);
            first.Branches.Should().Be(16, "12 + 1 + 1 + 2 значений отрасли");
            first.ResolvedBranches.Should().Be(1, "у 111764-4 отрасль без кода, название совпадает с разделом");
            first.ThematicBlocks.Should().Be(3, "у карточки 732740-6 тематического блока нет");
            first.AttributeSets.Should().Be(4);

            await using (var context = database.CreateContext())
            {
                var branches = await context.Set<BillLegalBranch>().AsNoTracking().ToListAsync();
                branches.Should().HaveCount(16);
                var resolvedByLabel = branches.Single(x => x.RawLabel == "Конституционный строй");
                resolvedByLabel.Code.Should().Be("010.000.000", "код раздела определяется по официальному названию");
                resolvedByLabel.TopCode.Should().Be("010");
                branches.Single(x => x.Code == "060.010.070").TopCode.Should().Be("060");

                var blocks = await context.Set<BillThematicBlock>().AsNoTracking().ToListAsync();
                blocks.Should().HaveCount(3);
                blocks.Should().OnlyContain(x => x.TopicId != null, "все названия фикстур распознаются справочником");

                var attributes = await context.Set<BillOfficialAttribute>().AsNoTracking().ToListAsync();
                attributes.Should().HaveCount(4);
                attributes.Should().OnlyContain(x => x.Source == "СОЗД" && x.ImportedAt != default);
                var committee = attributes.Single(x => x.ResponsibleCommittee!.Contains("Содружества Независимых Государств"));
                committee.ResponsibleCommittee.Should().Contain("Государств, евразийской интеграции", "запятая в названии не разделяет значения");
                committee.ProfileCommittee.Should().Contain("евразийской интеграции");
                committee.Form.Should().Be("Федеральный закон");

                var leafCode = await context.Set<ClassifierCode>().AsNoTracking().SingleAsync(x => x.Code == "100.120.000");
                leafCode.Level.Should().Be(2);
                leafCode.ParentCode.Should().Be("100.000.000");
                leafCode.Name.Should().Be("Таможенно-тарифное регулирование");
            }

            var requestsAfterFirstRun = site.Requests.Count;

            var branchIdsBefore = await GetActiveBranchIds(database);

            // Повторный импорт без --resume: строки обновляются на месте, активные счётчики не растут
            var second = await RunImport(database.ConnectionString, site.BaseUrl, resume: false);
            second.Imported.Should().Be(4);
            await AssertCounts(database, branches: 16, blocks: 3, attributes: 4);
            (await GetActiveBranchIds(database)).Should().BeEquivalentTo(branchIdsBefore,
                "совпавшие строки отрасли обновляются на месте, а не пересоздаются");

            // --resume: уже импортированные карточки не скачиваются
            var third = await RunImport(database.ConnectionString, site.BaseUrl, resume: true);
            third.Processed.Should().Be(0);
            third.Skipped.Should().Be(4);
            third.Imported.Should().Be(0);
            site.Requests.Count.Should().Be(requestsAfterFirstRun + 6,
                "второй прогон скачал robots.txt и четыре карточки, третий — только robots.txt");
            await AssertCounts(database, branches: 16, blocks: 3, attributes: 4);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Import_UnknownTextLabel_KeepsCodeNull()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        await using var site = new LocalSiteFixture();
        try
        {
            string[] numbers = ["111764-4"];
            await SeedBills(database, numbers);
            var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sozd", "sozd_111764-4.html");
            var unknownLabel = File.ReadAllText(path).Replace(
                "Конституционный строй", "Законодательство о торговле", StringComparison.Ordinal);
            site.AddRoute("/bill/111764-4", unknownLabel);
            await site.StartAsync();

            var summary = await RunImport(database.ConnectionString, site.BaseUrl, resume: false, numbers: numbers);

            summary.Imported.Should().Be(1);
            summary.ResolvedBranches.Should().Be(0, "старое название не совпадает с разделом — код не угадывается");
            await using var context = database.CreateContext();
            var branch = await context.Set<BillLegalBranch>().AsNoTracking().SingleAsync();
            branch.Code.Should().BeNull();
            branch.TopCode.Should().BeNull();
            branch.RawLabel.Should().Be("Законодательство о торговле");
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Import_LegacyLabel_ResolvesCodeFromSchemaTable()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        await using var site = new LocalSiteFixture();
        try
        {
            string[] numbers = ["111764-4"];
            await SeedBills(database, numbers);
            var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sozd", "sozd_111764-4.html");
            var legacyLabel = File.ReadAllText(path).Replace(
                "Конституционный строй", "Законодательство о промышленности", StringComparison.Ordinal);
            site.AddRoute("/bill/111764-4", legacyLabel);
            await site.StartAsync();

            var summary = await RunImport(database.ConnectionString, site.BaseUrl, resume: false, numbers: numbers);

            summary.ResolvedBranches.Should().Be(1, "метка Общеправового классификатора закрывается таблицей соответствия");
            await using var context = database.CreateContext();
            var branch = await context.Set<BillLegalBranch>().AsNoTracking().SingleAsync();
            branch.Code.Should().Be("090.010.000");
            branch.TopCode.Should().Be("090");
            branch.RawLabel.Should().Be("Законодательство о промышленности", "текст карточки сохраняется");
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Import_MissingCard_CountsFailureAndContinues()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        await using var site = new LocalSiteFixture();
        try
        {
            await SeedBills(database);
            // Отдаём только одну карточку: остальные три сайт вернёт как 404
            AddRoute(site, "953580-7");
            await site.StartAsync();

            var summary = await RunImport(database.ConnectionString, site.BaseUrl, resume: false);

            summary.Imported.Should().Be(1);
            summary.Failed.Should().Be(3);
            await AssertCounts(database, branches: 12, blocks: 1, attributes: 1);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Import_RobotsDisallow_StopsUnlessExplicitlyAllowed()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        await using var site = new LocalSiteFixture();
        try
        {
            await SeedBills(database);
            site.AddRoute("/robots.txt", "User-agent: *\nDisallow: /\n");
            AddRoutes(site);
            await site.StartAsync();

            var blocked = () => RunImport(database.ConnectionString, site.BaseUrl, resume: false);
            await blocked.Should().ThrowAsync<InvalidOperationException>();
            await AssertCounts(database, branches: 0, blocks: 0, attributes: 0);

            var summary = await RunImport(database.ConnectionString, site.BaseUrl, resume: false, allowDisallowedRobots: true);
            summary.Imported.Should().Be(4, "явный флаг оператора снимает остановку");
            await AssertCounts(database, branches: 16, blocks: 3, attributes: 4);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Import_WithParallelWorkers_PersistsSameAttributes()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        await using var site = new LocalSiteFixture();
        try
        {
            await SeedBills(database);
            AddRoutes(site);
            await site.StartAsync();

            var summary = await RunImport(database.ConnectionString, site.BaseUrl, resume: false, workers: 4);

            summary.Imported.Should().Be(4);
            summary.Failed.Should().Be(0);
            summary.Processed.Should().Be(4);
            await AssertCounts(database, branches: 16, blocks: 3, attributes: 4);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Import_CardWithParentheticalReferences_Succeeds()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        await using var site = new LocalSiteFixture();
        try
        {
            string[] numbers = ["1135461-6"];

            await SeedBills(database, numbers);
            AddRoutes(site, numbers);
            await site.StartAsync();

            var summary = await RunImport(database.ConnectionString, site.BaseUrl, resume: false, numbers: numbers);

            summary.Imported.Should().Be(1);
            summary.Failed.Should().Be(0);
            await AssertCounts(database, branches: 7, blocks: 1, attributes: 1);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Reimport_TextBranchGainsCode_UpdatesRowInPlace()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        await using var site = new LocalSiteFixture();
        try
        {
            string[] numbers = ["111764-4"];
            await SeedBills(database, numbers);
            AddRoutes(site, numbers);
            await site.StartAsync();

            var first = await RunImport(database.ConnectionString, site.BaseUrl, resume: false, numbers: numbers);
            first.Imported.Should().Be(1);
            var branchId = (await GetActiveBranchIds(database)).Should().ContainSingle().Subject;

            // Карточка меняется: у отрасли появляется код
            var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sozd", "sozd_111764-4.html");
            var withCode = File.ReadAllText(path).Replace(
                "Конституционный строй", "010.000.000 Конституционный строй", StringComparison.Ordinal);
            site.AddRoute("/bill/111764-4", withCode);

            var second = await RunImport(database.ConnectionString, site.BaseUrl, resume: false, numbers: numbers);

            second.Imported.Should().Be(1);
            second.Failed.Should().Be(0);
            await AssertCounts(database, branches: 1, blocks: 1, attributes: 1);
            (await GetActiveBranchIds(database)).Should().ContainSingle().Which.Should().Be(branchId,
                "строка обновляется на месте, а не пересоздаётся");
            await using var context = database.CreateContext();
            var branch = await context.Set<BillLegalBranch>().AsNoTracking().SingleAsync();
            branch.Code.Should().Be("010.000.000");
            branch.TopCode.Should().Be("010");
            branch.RawLabel.Should().Be("Конституционный строй");
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    private static async Task AssertCounts(DatabaseFixture database, int branches, int blocks, int attributes)
    {
        await using var context = database.CreateContext();
        (await context.Set<BillLegalBranch>().AsNoTracking().CountAsync(x => x.DeletedAt == null)).Should().Be(branches);
        (await context.Set<BillThematicBlock>().AsNoTracking().CountAsync()).Should().Be(blocks);
        (await context.Set<BillOfficialAttribute>().AsNoTracking().CountAsync()).Should().Be(attributes);
    }

    private static async Task<List<Guid>> GetActiveBranchIds(DatabaseFixture database)
    {
        await using var context = database.CreateContext();
        return await context.Set<BillLegalBranch>().AsNoTracking()
            .Where(x => x.DeletedAt == null)
            .Select(x => x.Id)
            .ToListAsync();
    }

    private static async Task SeedBills(DatabaseFixture database, IReadOnlyCollection<string>? numbers = null)
    {
        await using var context = database.CreateContext();
        foreach (var number in numbers ?? Numbers)
        {
            context.Add(new Bill
            {
                Number = number,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow,
                DeletedAt = null,
            });
        }
        await context.SaveChangesAsync();
    }

    private static void AddRoutes(LocalSiteFixture site, IReadOnlyCollection<string>? numbers = null)
    {
        foreach (var number in numbers ?? Numbers)
        {
            AddRoute(site, number);
        }
    }

    private static void AddRoute(LocalSiteFixture site, string number)
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "sozd", $"sozd_{number}.html");
        site.AddRoute($"/bill/{number}", File.ReadAllText(path));
    }

    private static async Task<SozdSummary> RunImport(string connectionString, string baseUrl, bool resume,
        bool allowDisallowedRobots = false, int workers = 1, IReadOnlyCollection<string>? numbers = null)
    {
        await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFilePath: null);
        var importer = provider.GetRequiredService<SozdImporter>();
        return await importer.Import(new SozdOptions
        {
            BaseUrl = baseUrl,
            DelayMs = 0,
            Workers = workers,
            Resume = resume,
            Numbers = numbers ?? Numbers,
            AllowDisallowedRobots = allowDisallowedRobots,
        }, CancellationToken.None);
    }
}