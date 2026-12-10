namespace DumaLens.Entities.ValidationConstants;

/// <summary>
/// Константы личного рабочего места исследователя и экспорта (Э12, 17-roles-design.md §7)
/// </summary>
public static class WorkspaceValidationConstants
{
    /// <summary>
    /// Максимальная длина названия сохранённого запроса или коллекции
    /// </summary>
    public const int NameMaxLength = 200;

    /// <summary>
    /// Максимальная длина канонической строки сохранённого запроса
    /// </summary>
    public const int QueryStringMaxLength = 2048;

    /// <summary>
    /// Максимальная длина описания коллекции
    /// </summary>
    public const int DescriptionMaxLength = 1000;

    /// <summary>
    /// Максимальная длина ключа элемента коллекции (номер законопроекта или id сайта)
    /// </summary>
    public const int ItemKeyMaxLength = 64;

    /// <summary>
    /// Максимальная длина значения типа элемента коллекции (vote/bill)
    /// </summary>
    public const int ItemTypeMaxLength = 16;

    /// <summary>
    /// Лимит строк экспорта по умолчанию
    /// </summary>
    public const int ExportMaxRowsDefault = 10_000;

    /// <summary>
    /// Наименьший допустимый лимит строк экспорта
    /// </summary>
    public const int ExportMaxRowsMin = 1;

    /// <summary>
    /// Наибольший допустимый лимит строк экспорта
    /// </summary>
    public const int ExportMaxRowsLimit = 100_000;

    /// <summary>
    /// Размер порции строк потокового экспорта по умолчанию (один запрос к БД на порцию)
    /// </summary>
    public const int ExportChunkSizeDefault = 1000;

    /// <summary>
    /// Наименьший допустимый размер порции строк экспорта
    /// </summary>
    public const int ExportChunkSizeMin = 1;

    /// <summary>
    /// Наибольший допустимый размер порции строк экспорта
    /// </summary>
    public const int ExportChunkSizeMax = 10_000;

    /// <summary>
    /// Токен формата экспорта CSV
    /// </summary>
    public const string ExportFormatCsv = "csv";

    /// <summary>
    /// Токен формата экспорта JSON
    /// </summary>
    public const string ExportFormatJson = "json";
}