using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Строка очереди модерации: pending-привязка к законопроекту или голосованию
/// </summary>
public class TagQueueItemDbModel
{
    /// <summary>
    /// Идентификатор бина привязки: законопроект — Guid, голосование — Guid
    /// </summary>
    public Guid EntityId { get; set; }

    /// <summary>
    /// Тип объекта: bill или vote
    /// </summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Внешний ключ объекта: номер законопроекта или id голосования на сайте
    /// </summary>
    public string EntityKey { get; set; } = string.Empty;

    /// <summary>
    /// Подпись объекта для интерфейса (номер законопроекта или заголовок голосования)
    /// </summary>
    public string EntityTitle { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор тега
    /// </summary>
    public Guid TagId { get; set; }

    /// <summary>
    /// Машинное имя тега
    /// </summary>
    public string TagSlug { get; set; } = string.Empty;

    /// <summary>
    /// Название тега
    /// </summary>
    public string TagTitle { get; set; } = string.Empty;

    /// <summary>
    /// Источник привязки
    /// </summary>
    public TagBindingSource Source { get; set; }

    /// <summary>
    /// Причина привязки или сработавшее правило/фрагмент
    /// </summary>
    public string? Justification { get; set; }

    /// <summary>
    /// Уверенность автоматической привязки (0–1); у ручной — null
    /// </summary>
    public decimal? Confidence { get; set; }

    /// <summary>
    /// Число независимых признаков автоматической привязки
    /// </summary>
    public int EvidenceCount { get; set; }

    /// <summary>
    /// Когда привязка создана
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}