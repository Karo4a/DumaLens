using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="CollectionItem"/> (элемента коллекции)
/// </summary>
public interface ICollectionItemWriteRepository : IDbWriter<CollectionItem>
{
}