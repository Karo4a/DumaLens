using DumaLens.Entities.Contracts;
using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Entities;

/// <summary>
/// Привязка редакционного тега к законопроекту
/// </summary>
/// <remarks>
/// Ключ — составной (<see cref="BillId"/>, <see cref="TagId"/>), суррогатного идентификатора нет:
/// привязка — факт разметки, а не самостоятельная сущность. Строки не удаляются физически:
/// отклонение меняет статус, поэтому история и аудит сохраняются.
/// </remarks>
public class BillTag : IEntityWithAudit
{
    /// <summary>
    /// Идентификатор законопроекта
    /// </summary>
    public Guid BillId { get; set; }

    /// <summary>
    /// Идентификатор тега
    /// </summary>
    public Guid TagId { get; set; }

    /// <summary>
    /// Статус привязки
    /// </summary>
    public TagBindingStatus Status { get; set; }

    /// <summary>
    /// Источник привязки
    /// </summary>
    public TagBindingSource Source { get; set; }

    /// <summary>
    /// Автор ручной привязки (для автотегирования — null)
    /// </summary>
    public Guid? AssignedBy { get; set; }

    /// <summary>
    /// Причина привязки или сработавшее правило
    /// </summary>
    public string? Justification { get; set; }

    /// <summary>
    /// Уверенность автоматической привязки (0–1); у ручной — null
    /// </summary>
    public decimal? Confidence { get; set; }

    /// <summary>
    /// Число независимых признаков автоматической привязки (правил и совпадений)
    /// </summary>
    public int EvidenceCount { get; set; }

    /// <summary>
    /// Версия словаря/правил
    /// </summary>
    public string? MethodVersion { get; set; }

    /// <summary>
    /// Кто проверил привязку
    /// </summary>
    public Guid? ReviewedBy { get; set; }

    /// <summary>
    /// Когда привязка проверена
    /// </summary>
    public DateTimeOffset? ReviewedAt { get; set; }

    /// <inheritdoc cref="IEntityWithAudit.CreatedAt"/>
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc cref="IEntityWithAudit.UpdatedAt"/>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// Законопроект
    /// </summary>
    public Bill Bill { get; set; } = null!;

    /// <summary>
    /// Тег
    /// </summary>
    public Tag Tag { get; set; } = null!;
}