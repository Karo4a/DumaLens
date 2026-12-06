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
/// Если две метки одного законопроекта ведут в один код, код получает первая строка, вторая помечается
/// удалённой: уникальный индекс <c>(BillId, Code)</c> не допускает двух активных строк с одним кодом,
/// и повторный разбор карточки импортёром поступил бы так же.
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

        if (rows.Count == 0)
        {
            stopwatch.Stop();
            return new LegalBranchNormalizeSummary(0, 0, 0, 0, dryRun, stopwatch.Elapsed);
        }

        // Коды, уже занятые активными строками этих законопроектов: вторая строка с тем же кодом
        // упала бы на уникальном индексе (BillId, Code)
        var billIds = rows.Select(x => x.BillId).Distinct().ToList();
        var takenCodes = (await reader.Read<BillLegalBranch>()
                .NotDeletedAt()
                .Where(x => x.Code != null && billIds.Contains(x.BillId))
                .Select(x => new { x.BillId, x.Code })
                .ToListAsync(cancellationToken))
            .Select(x => (x.BillId, x.Code!))
            .ToHashSet();

        var resolved = 0;
        var duplicates = 0;
        var changed = 0;
        foreach (var row in rows.OrderBy(x => x.BillId).ThenBy(x => x.CreatedAt).ThenBy(x => x.Id))
        {
            if (!LegalBranchCodeResolver.TryResolve(row.RawLabel, index, out var code))
            {
                continue;
            }

            resolved++;
            var duplicate = !takenCodes.Add((row.BillId, code));
            if (duplicate)
            {
                duplicates++;
            }

            if (dryRun)
            {
                continue;
            }

            if (duplicate)
            {
                branchWriter.Delete(row);
            }
            else
            {
                row.Code = code;
                row.TopCode = code[..3];
                branchWriter.Edit(row);
            }

            changed++;
            if (changed % BatchSize == 0)
            {
                await unitOfWork.SaveChangesAsync(cancellationToken);
            }
        }

        if (!dryRun && changed % BatchSize != 0)
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }

        stopwatch.Stop();
        return new LegalBranchNormalizeSummary(
            rows.Count,
            resolved,
            rows.Count - resolved,
            duplicates,
            dryRun,
            stopwatch.Elapsed);
    }
}

/// <summary>
/// Итог заполнения кодов отрасли
/// </summary>
/// <param name="Scanned">Активных строк отрасли без кода</param>
/// <param name="Resolved">Строк, где код определён по названию раздела</param>
/// <param name="Unresolved">Строк, оставшихся текстовыми (метка не совпала с разделом)</param>
/// <param name="Duplicates">Строк, помеченных удалёнными: метка ведёт в код, уже занятый другой строкой законопроекта</param>
/// <param name="DryRun">Признак прогона без записи</param>
/// <param name="Elapsed">Затраченное время</param>
public sealed record LegalBranchNormalizeSummary(int Scanned, int Resolved, int Unresolved, int Duplicates, bool DryRun, TimeSpan Elapsed);