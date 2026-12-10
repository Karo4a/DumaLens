using DumaLens.Entities.ValidationConstants;

namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// План экспорта выборки поиска: проверенный запрос, формат, метаданные файла и число строк
/// </summary>
/// <remarks>
/// План собирается до первой записи в тело ответа: к этому моменту лимит строк уже проверен,
/// а размер выборки известен, поэтому порционные запросы к БД не пересчитывают общее число совпадений.
/// </remarks>
public class VoteSearchExportPlanModel
{
    /// <summary>
    /// Запрос поиска (пагинация игнорируется)
    /// </summary>
    public VoteSearchQueryModel Query { get; set; } = new();

    /// <summary>
    /// Число строк выборки (0 — фильтр без совпадений)
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Нормализованный формат файла: csv или json
    /// </summary>
    public string Format { get; set; } = WorkspaceValidationConstants.ExportFormatCsv;

    /// <summary>
    /// Имя файла для браузера
    /// </summary>
    public string FileName { get; set; } = string.Empty;

    /// <summary>
    /// MIME-тип содержимого файла
    /// </summary>
    public string ContentType { get; set; } = string.Empty;
}