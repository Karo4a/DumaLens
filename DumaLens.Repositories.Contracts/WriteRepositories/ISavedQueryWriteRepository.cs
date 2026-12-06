using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="SavedQuery"/> (сохранённого поискового запроса)
/// </summary>
public interface ISavedQueryWriteRepository : IDbWriter<SavedQuery>
{
}