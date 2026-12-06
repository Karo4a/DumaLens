using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Личные коллекции исследователя (Э12)
/// </summary>
public interface ICollectionService
{
    /// <summary>
    /// Возвращает коллекции владельца со счётчиками элементов
    /// </summary>
    Task<IReadOnlyCollection<CollectionModel>> GetList(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает коллекцию владельца с элементами (чужие коллекции недоступны)
    /// </summary>
    Task<CollectionModel> Get(Guid id, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Создаёт коллекцию владельца
    /// </summary>
    Task<CollectionModel> Create(CreateCollectionModel model, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Изменяет название и описание коллекции владельца
    /// </summary>
    Task<CollectionModel> Update(Guid id, UpdateCollectionModel model, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет (soft-delete) коллекцию владельца
    /// </summary>
    Task Delete(Guid id, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Добавляет голосование или законопроект в коллекцию владельца (повторное добавление — без дубля)
    /// </summary>
    Task<AddCollectionItemResultModel> AddItem(Guid id, AddCollectionItemModel model, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет элемент коллекции владельца
    /// </summary>
    Task RemoveItem(Guid id, string itemType, string itemKey, Guid ownerId, CancellationToken cancellationToken);
}