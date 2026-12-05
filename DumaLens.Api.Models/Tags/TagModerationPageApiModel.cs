namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Справочник тегов и очередь модерации
/// </summary>
public class TagModerationPageApiModel
{
    /// <summary>
    /// Все теги справочника
    /// </summary>
    public IReadOnlyCollection<TagApiModel> Tags { get; set; } = [];

    /// <summary>
    /// Очередь pending-привязок
    /// </summary>
    public IReadOnlyCollection<TagQueueItemApiModel> Queue { get; set; } = [];

    /// <summary>
    /// Общее число pending-привязок с учётом фильтров
    /// </summary>
    public int QueueTotalCount { get; set; }
}