namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Исправление нормализации
/// </summary>
public class CorrectionApiModel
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
    /// Статус: applied или reverted
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Время создания
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}