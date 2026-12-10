using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Экспорт выборки поиска и личных коллекций в CSV/JSON (ФТ-54, ФТ-62)
/// </summary>
/// <remarks>
/// Выборка поиска может занимать десятки мегабайт, поэтому она готовится в два шага:
/// <see cref="PrepareSearchExport"/> проверяет запрос и лимит строк до записи тела ответа и отдаёт план,
/// <see cref="WriteSearchExport"/> пишет файл по этому плану порциями — память не зависит от числа строк.
/// </remarks>
public interface IExportService
{
    /// <summary>
    /// Готовит план экспорта выборки поиска: формат, имя файла, проверку лимита строк и число строк
    /// </summary>
    /// <param name="query">Запрос поиска (пагинация игнорируется)</param>
    /// <param name="format">Формат: csv или json</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>План экспорта: запрос, формат, метаданные файла и число строк</returns>
    /// <exception cref="Exceptions.DumaLensValidationException">
    /// Неизвестный формат или выборка больше лимита строк — нужно сузить фильтр
    /// </exception>
    Task<VoteSearchExportPlanModel> PrepareSearchExport(VoteSearchQueryModel query, string format, CancellationToken cancellationToken);

    /// <summary>
    /// Пишет выборку поиска в поток порциями (CSV — UTF-8 с BOM, разделитель `;`; JSON — те же поля плюс фракционная статистика)
    /// </summary>
    /// <param name="plan">План из <see cref="PrepareSearchExport"/>: размер выборки уже известен</param>
    /// <param name="target">Целевой поток (тело HTTP-ответа или файл)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <exception cref="Exceptions.DumaLensValidationException">Неизвестный формат (план собран в обход подготовки)</exception>
    Task WriteSearchExport(VoteSearchExportPlanModel plan, Stream target, CancellationToken cancellationToken);

    /// <summary>
    /// Экспортирует коллекцию владельца (чужая коллекция недоступна)
    /// </summary>
    /// <remarks>Число элементов коллекции ограничено лимитом строк экспорта, поэтому файл собирается в памяти целиком.</remarks>
    /// <param name="collectionId">Идентификатор коллекции</param>
    /// <param name="format">Формат: csv или json</param>
    /// <param name="ownerId">Идентификатор владельца</param>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Готовый файл с содержимым</returns>
    /// <exception cref="Exceptions.DumaLensNotFoundException">Коллекция не найдена у владельца</exception>
    /// <exception cref="Exceptions.DumaLensValidationException">Неизвестный формат или коллекция больше лимита строк</exception>
    Task<ExportFileModel> ExportCollection(Guid collectionId, string format, Guid ownerId, CancellationToken cancellationToken);
}