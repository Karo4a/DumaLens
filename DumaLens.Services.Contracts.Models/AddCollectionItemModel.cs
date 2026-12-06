namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Добавление элемента в личную коллекцию
/// </summary>
public class AddCollectionItemModel
{
    /// <summary>
    /// Тип элемента (vote/bill)
    /// </summary>
    public string ItemType { get; set; } = string.Empty;

    /// <summary>
    /// Ключ элемента (id сайта или номер законопроекта)
    /// </summary>
    public string ItemKey { get; set; } = string.Empty;
}