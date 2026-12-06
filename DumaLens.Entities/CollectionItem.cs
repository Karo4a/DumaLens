using DumaLens.Entities.Contracts;
using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Entities;

/// <summary>
/// Элемент личной коллекции: голосование или законопроект
/// </summary>
/// <remarks>
/// Ключ — составной (<see cref="CollectionId"/>, <see cref="ItemType"/>, <see cref="ItemKey"/>):
/// повторное добавление того же объекта не создаёт дубль. <see cref="ItemKey"/> хранит
/// идентификатор голосования на сайте или номер законопроекта в исходном виде.
/// </remarks>
public class CollectionItem : IEntityWithAudit
{
    /// <summary>
    /// Идентификатор коллекции
    /// </summary>
    public Guid CollectionId { get; set; }

    /// <summary>
    /// Тип элемента (голосование/законопроект)
    /// </summary>
    public CollectionItemType ItemType { get; set; }

    /// <summary>
    /// Ключ элемента: идентификатор голосования на сайте или номер законопроекта
    /// </summary>
    public string ItemKey { get; set; } = string.Empty;

    /// <inheritdoc cref="IEntityWithAudit.CreatedAt"/>
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc cref="IEntityWithAudit.UpdatedAt"/>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// Коллекция
    /// </summary>
    public Collection Collection { get; set; } = null!;
}