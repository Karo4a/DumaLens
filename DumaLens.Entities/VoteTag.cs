using DumaLens.Entities.Contracts;
using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Entities;

/// <summary>
/// Привязка редакционного тега к голосованию
/// </summary>
/// <remarks>
/// Используется только для голосований без законопроекта (процедурные, поправки): голосования
/// с <see cref="Vote.BillId"/> наследуют теги законопроекта. Ключ — составной
/// (<see cref="VoteId"/>, <see cref="TagId"/>), физического удаления нет.
/// </remarks>
public class VoteTag : IEntityWithAudit
{
    /// <summary>
    /// Идентификатор голосования
    /// </summary>
    public Guid VoteId { get; set; }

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
    /// Голосование
    /// </summary>
    public Vote Vote { get; set; } = null!;

    /// <summary>
    /// Тег
    /// </summary>
    public Tag Tag { get; set; } = null!;
}