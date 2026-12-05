namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Страница журнала аудита
/// </summary>
public class AuditPageApiModel
{
    /// <summary>
    /// Общее число записей
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Записи страницы
    /// </summary>
    public IReadOnlyCollection<AuditItemApiModel> Items { get; set; } = [];
}