namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Строка очереди модерации
/// </summary>
public class TagQueueItemModel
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
    /// Внешний ключ объекта (номер законопроекта или id голосования)
    /// </summary>
    public string EntityKey { get; set; } = string.Empty;

    /// <summary>
    /// Подпись объекта для интерфейса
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
    /// Источник привязки (manual/auto_keyword)
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Причина привязки или сработавшее правило
    /// </summary>
    public string? Justification { get; set; }

    /// <summary>
    /// Уверенность автоматической привязки (0–1); null у ручной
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