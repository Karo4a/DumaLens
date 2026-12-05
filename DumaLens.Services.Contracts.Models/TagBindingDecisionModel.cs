namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Решение Модератора по привязке тега в очереди
/// </summary>
public class TagBindingDecisionModel
{
    /// <summary>
    /// Идентификатор объекта привязки
    /// </summary>
    public Guid EntityId { get; set; }

    /// <summary>
    /// Тип объекта: bill или vote
    /// </summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор тега
    /// </summary>
    public Guid TagId { get; set; }

    /// <summary>
    /// Причина отклонения (обязательна для reject)
    /// </summary>
    public string? Reason { get; set; }
}