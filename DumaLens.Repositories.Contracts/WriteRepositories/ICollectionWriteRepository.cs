using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="Collection"/> (личной коллекции)
/// </summary>
public interface ICollectionWriteRepository : IDbWriter<Collection>
{
}