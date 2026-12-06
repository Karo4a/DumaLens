using DumaLens.Repositories.Contracts.Models;

namespace DumaLens.Repositories.Contracts.ReadRepositories;

/// <summary>
/// Репозиторий чтения личных коллекций
/// </summary>
public interface ICollectionReadRepository
{
    /// <summary>
    /// Возвращает коллекции владельца со счётчиками элементов
    /// </summary>
    Task<IReadOnlyCollection<CollectionDbModel>> GetByOwner(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает коллекцию по идентификатору без проверки владельца (проверка — в сервисе)
    /// </summary>
    Task<CollectionDbModel?> GetById(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает коллекцию владельца с указанным названием (проверка уникальности)
    /// </summary>
    Task<CollectionDbModel?> GetByOwnerAndName(Guid ownerId, string name, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает элементы коллекции
    /// </summary>
    Task<IReadOnlyCollection<CollectionItemDbModel>> GetItems(Guid collectionId, CancellationToken cancellationToken);
}