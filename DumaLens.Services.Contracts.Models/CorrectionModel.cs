namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Исправление нормализации
/// </summary>
public class CorrectionModel
{
    /// <summary>
    /// Идентификатор исправления
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Тип объекта
    /// </summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор объекта
    /// </summary>
    public string EntityId { get; set; } = string.Empty;

    /// <summary>
    /// Поле
    /// </summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>
    /// Прежнее значение
    /// </summary>
    public string? OldValue { get; set; }

    /// <summary>
    /// Новое значение
    /// </summary>
    public string? NewValue { get; set; }

    /// <summary>
    /// Причина
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Статус (applied/reverted)
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Время создания
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}