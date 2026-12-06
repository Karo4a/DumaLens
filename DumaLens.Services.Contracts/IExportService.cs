using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Экспорт выборки поиска и личных коллекций в CSV/JSON (ФТ-54, ФТ-62)
/// </summary>
public interface IExportService
{
    /// <summary>
    /// Экспортирует выборку поиска (не более лимита строк; сверх лимита — ошибка валидации)
    /// </summary>
    Task<ExportFileModel> ExportSearch(VoteSearchQueryModel query, string format, CancellationToken cancellationToken);

    /// <summary>
    /// Экспортирует коллекцию владельца (чужая коллекция недоступна)
    /// </summary>
    Task<ExportFileModel> ExportCollection(Guid collectionId, string format, Guid ownerId, CancellationToken cancellationToken);
}