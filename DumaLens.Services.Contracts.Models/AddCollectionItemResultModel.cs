namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Результат добавления элемента в коллекцию
/// </summary>
public class AddCollectionItemResultModel
{
    /// <summary>
    /// Элемент коллекции (существующий или созданный)
    /// </summary>
    public CollectionItemModel Item { get; set; } = new();

    /// <summary>
    /// true — элемент создан; false — уже был в коллекции (повтор идемпотентен)
    /// </summary>
    public bool Created { get; set; }
}