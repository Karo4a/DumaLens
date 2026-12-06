using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Проекция элемента коллекции
/// </summary>
public class CollectionItemDbModel
{
    /// <summary>
    /// Идентификатор коллекции
    /// </summary>
    public Guid CollectionId { get; set; }

    /// <summary>
    /// Тип элемента
    /// </summary>
    public CollectionItemType ItemType { get; set; }

    /// <summary>
    /// Ключ элемента
    /// </summary>
    public string ItemKey { get; set; } = string.Empty;

    /// <summary>
    /// Дата добавления
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}