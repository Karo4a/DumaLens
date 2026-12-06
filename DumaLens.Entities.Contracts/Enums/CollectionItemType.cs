namespace DumaLens.Entities.Contracts.Enums;

/// <summary>
/// Тип элемента личной коллекции
/// </summary>
public enum CollectionItemType
{
    /// <summary>
    /// Голосование (ключ — идентификатор на сайте голосований)
    /// </summary>
    Vote = 0,

    /// <summary>
    /// Законопроект (ключ — номер, например 500091-8)
    /// </summary>
    Bill = 1,
}