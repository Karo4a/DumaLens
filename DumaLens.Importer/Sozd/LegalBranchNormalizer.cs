using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Repositories.Contracts.WriteRepositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace DumaLens.Importer.Sozd;

/// <summary>
/// Заполнение кода отрасли у существующих строк, где в карточке СОЗД был только текст
/// </summary>
/// <remarks>
/// Повторяет правило импортёра (<see cref="LegalBranchCodeResolver"/>): код раздела верхнего уровня
/// определяется по дословному совпадению названия. Команда идемпотентна — строки с кодом не меняются,
/// повторный запуск даёт ноль изменений. Время импорта строки (<c>ImportedAt</c>) не трогается:
/// это не новый импорт из СОЗД, а восстановление признака по справочнику.
/// </remarks>
public sealed class LegalBranchNormalizer
{
    private const int BatchSize = 500;

    private readonly IReader reader;
    private readonly IBillLegalBranchWriteRepository branchWriter;
    private readonly IUnitOfWork unitOfWork;

    /// <summary>
    /// Конструктор
    /// </summary>
    public LegalBranchNormalizer(IReader reader, IBillLegalBranchWriteRepository branchWriter, IUnitOfWork unitOfWork)
    {
        this.reader = reader;
        this.branchWriter = branchWriter;
        this.unitOfWork = unitOfWork;
    }

    /// <summary>
    /// Дополняет код у активных строк отрасли, где он не был указан в карточке
    /// </summary>
    /// <param name="dryRun">Только посчитать совпадения, не записывая изменения</param>
    /// <param name="cancellationToken">Токен отмены</param>
    public async Task<LegalBranchNormalizeSummary> Run(bool dryRun, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var codes = await reader.Read<ClassifierCode>().ToListAsync(cancellationToken);
        var aliases = await reader.Read<LegalBranchLabelAlias>().ToListAsync(cancellationToken);
        var index = LegalBranchCodeResolver.BuildIndex(codes, aliases);
        var rows = await reader.Read<BillLegalBranch>()
            .NotDeletedAt()
            .Where(x => x.Code == null)
            .ToListAsync(cancellationToken);

        var resolved = 0;
        var updated = 0;
        foreach (var row in rows)
        {
            if (!LegalBranchCodeResolver.TryResolve(row.RawLabel, index, out var code))
            {
                continue;
            }

            resolved++;
            if (dryRun)
            {
                continue;
            }

            row.Code = code;
            row.TopCode = code[..3];
            branchWriter.Edit(row);
            updated++;
            if (updated % BatchSize == 0)
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        if (!dryRun && updated % BatchSize != 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        stopwatch.Stop();
        return new LegalBranchNormalizeSummary(rows.Count, resolved, rows.Count - resolved, dryRun, stopwatch.Elapsed);
    }
}

/// <summary>
/// Итог заполнения кодов отрасли
/// </summary>
/// <param name="Scanned">Активных строк отрасли без кода</param>
/// <param name="Resolved">Строк, где код определён по названию раздела</param>
/// <param name="Unresolved">Строк, оставшихся текстовыми (метка не совпала с разделом)</param>
/// <param name="DryRun">Признак прогона без записи</param>
/// <param name="Elapsed">Затраченное время</param>
public sealed record LegalBranchNormalizeSummary(int Scanned, int Resolved, int Unresolved, bool DryRun, TimeSpan Elapsed);