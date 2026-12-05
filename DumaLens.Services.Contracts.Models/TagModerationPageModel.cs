namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Модераторский справочник тегов и очередь привязок
/// </summary>
public class TagModerationPageModel
{
    /// <summary>
    /// Все теги справочника (active, merged, archived)
    /// </summary>
    public IReadOnlyCollection<TagModel> Tags { get; set; } = [];

    /// <summary>
    /// Очередь модерации (pending-привязки)
    /// </summary>
    public IReadOnlyCollection<TagQueueItemModel> Queue { get; set; } = [];

    /// <summary>
    /// Общее число pending-привязок с учётом фильтров
    /// </summary>
    public int QueueTotalCount { get; set; }
}