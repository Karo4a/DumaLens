namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Страница журнала аудита
/// </summary>
public class AuditPageModel
{
    /// <summary>
    /// Общее число записей
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Записи страницы
    /// </summary>
    public IReadOnlyCollection<AuditItemModel> Items { get; set; } = [];
}