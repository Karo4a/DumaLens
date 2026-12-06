using DumaLens.Entities;
using DumaLens.Importer.Sozd;
using DumaLens.Importer.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DumaLens.Importer.Tests.Integration;

/// <summary>
/// Заполнение кода отрасли у существующих строк без кода (команда normalize-branches)
/// </summary>
public sealed class LegalBranchNormalizerTests
{
    [SkippableFact]
    public async Task Normalize_ResolvesKnownLabelAndIsIdempotent()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        try
        {
            await SeedBranches(database, "Конституционный строй", "Законодательство о торговле");
            await using var provider = ImporterHost.BuildServiceProvider(database.ConnectionString, logFilePath: null);
            await using var scope = provider.CreateAsyncScope();
            var normalizer = scope.ServiceProvider.GetRequiredService<LegalBranchNormalizer>();

            // Замер: совпадение считается, база не меняется
            var dryRun = await normalizer.Run(dryRun: true, CancellationToken.None);
            dryRun.Scanned.Should().Be(2);
            dryRun.Resolved.Should().Be(1);
            dryRun.Unresolved.Should().Be(1);
            (await ReadBranches(database)).Should().OnlyContain(x => x.Code == null, "замер не пишет в базу");

            // Применение: код раздела появляется у известного названия, неизвестная метка остаётся текстом
            var applied = await normalizer.Run(dryRun: false, CancellationToken.None);
            applied.Resolved.Should().Be(1);
            var rows = await ReadBranches(database);
            var resolved = rows.Single(x => x.RawLabel == "Конституционный строй");
            resolved.Code.Should().Be("010.000.000");
            resolved.TopCode.Should().Be("010");
            rows.Single(x => x.RawLabel == "Законодательство о торговле").Code.Should().BeNull();

            // Повторный прогон: строка с кодом больше не участвует, изменений нет
            var second = await normalizer.Run(dryRun: false, CancellationToken.None);
            second.Scanned.Should().Be(1);
            second.Resolved.Should().Be(0);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Normalize_ResolvesLabelFromSchemaTable()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        try
        {
            // Метка Общеправового классификатора 1993 года: среди названий разделов 511 её нет,
            // код определяется только справочником соответствий из миграции
            await SeedBranches(database, "Уголовное законодательство");
            await using var provider = ImporterHost.BuildServiceProvider(database.ConnectionString, logFilePath: null);
            await using var scope = provider.CreateAsyncScope();
            var normalizer = scope.ServiceProvider.GetRequiredService<LegalBranchNormalizer>();

            var applied = await normalizer.Run(dryRun: false, CancellationToken.None);

            applied.Resolved.Should().Be(1);
            var row = (await ReadBranches(database)).Single();
            row.Code.Should().Be("170.000.000");
            row.TopCode.Should().Be("170");
            row.RawLabel.Should().Be("Уголовное законодательство", "текстовая метка карточки сохраняется");
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [SkippableFact]
    public async Task Normalize_KeepsOneRowWhenTwoLabelsResolveToSameCode()
    {
        var database = new DatabaseFixture();
        await database.InitializeAsync();
        Skip.If(database.SkipReason != null, database.SkipReason);
        try
        {
            // «Гражданское законодательство» ведёт в 030.000.000 по таблице соответствий,
            // «Гражданское право» — в тот же код по названию раздела: две активные строки
            // с одним кодом не пропустит уникальный индекс (BillId, Code)
            await SeedBranches(database, "Гражданское законодательство", "Гражданское право");
            await using var provider = ImporterHost.BuildServiceProvider(database.ConnectionString, logFilePath: null);
            await using var scope = provider.CreateAsyncScope();
            var normalizer = scope.ServiceProvider.GetRequiredService<LegalBranchNormalizer>();

            var applied = await normalizer.Run(dryRun: false, CancellationToken.None);

            applied.Resolved.Should().Be(2, "обе метки определяются по справочнику");
            applied.Duplicates.Should().Be(1);
            var rows = await ReadBranches(database);
            rows.Count(x => x.Code == "030.000.000").Should().Be(1, "код остаётся у одной строки");
            var kept = rows.Single(x => x.Code != null);
            kept.DeletedAt.Should().BeNull();
            var removed = rows.Single(x => x.Code == null);
            removed.DeletedAt.Should().NotBeNull("вторая строка помечается удалённой, чтобы не упасть на индексе");
            removed.RawLabel.Should().NotBe(kept.RawLabel);

            // Повторный прогон: активных строк без кода не осталось
            var second = await normalizer.Run(dryRun: false, CancellationToken.None);
            second.Scanned.Should().Be(0);
            second.Duplicates.Should().Be(0);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    private static async Task SeedBranches(DatabaseFixture database, params string[] labels)
    {
        await using var context = database.CreateContext();
        var now = DateTimeOffset.UtcNow;
        var bill = new Bill
        {
            Number = "111764-4",
            CreatedAt = now,
            UpdatedAt = now,
            DeletedAt = null,
        };
        context.Add(bill);
        foreach (var label in labels)
        {
            context.Add(new BillLegalBranch
            {
                BillId = bill.Id,
                Code = null,
                TopCode = null,
                RawLabel = label,
                Source = "СОЗД",
                ImportedAt = now,
                CreatedAt = now,
                UpdatedAt = now,
                DeletedAt = null,
            });
        }
        await context.SaveChangesAsync();
    }

    private static async Task<List<BillLegalBranch>> ReadBranches(DatabaseFixture database)
    {
        await using var context = database.CreateContext();
        return await context.Set<BillLegalBranch>().AsNoTracking().OrderBy(x => x.RawLabel).ToListAsync();
    }
}