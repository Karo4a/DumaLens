using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Entities;

/// <summary>
/// Исправление нормализации редакционного слоя
/// </summary>
/// <remarks>
/// Хранит старое и новое значение, автора, причину и статус; откат — новая запись,
/// а не удаление (17-roles-design.md, §8). Голоса депутатов и агрегаты не исправляются.
/// </remarks>
public class DataCorrection
{
    /// <summary>
    /// Идентификатор исправления
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Тип объекта (vote)
    /// </summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор объекта в строковом виде
    /// </summary>
    public string EntityId { get; set; } = string.Empty;

    /// <summary>
    /// Исправляемое поле (stage, bill, title)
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

    /// <summary>
    /// Время последнего изменения
    /// </summary>
    public DateTimeOffset UpdatedAt { get; set; }
}