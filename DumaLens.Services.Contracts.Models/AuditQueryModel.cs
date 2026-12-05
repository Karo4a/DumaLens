namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Запрос страницы журнала аудита
/// </summary>
public class AuditQueryModel
{
    /// <summary>
    /// Номер страницы (с 1)
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Размер страницы
    /// </summary>
    public int PageSize { get; set; } = 50;

    /// <summary>
    /// Фильтр по типу объекта (null — все)
    /// </summary>
    public string? EntityType { get; set; }

    /// <summary>
    /// Фильтр по коду действия (null — все)
    /// </summary>
    public string? Action { get; set; }

    /// <summary>
    /// Начало периода по дате записи (включительно; null — без ограничения)
    /// </summary>
    public DateOnly? From { get; set; }

    /// <summary>
    /// Конец периода по дате записи (включительно; null — без ограничения)
    /// </summary>
    public DateOnly? To { get; set; }
}