using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Проекция исправления нормализации
/// </summary>
public class TagCorrectionDbModel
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
    /// Исправляемое поле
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
    /// Причина исправления
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Статус исправления
    /// </summary>
    public CorrectionStatus Status { get; set; }

    /// <summary>
    /// Автор исправления
    /// </summary>
    public Guid? CreatedBy { get; set; }

    /// <summary>
    /// Кто выполнил откат
    /// </summary>
    public Guid? ReviewedBy { get; set; }

    /// <summary>
    /// Время создания
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}