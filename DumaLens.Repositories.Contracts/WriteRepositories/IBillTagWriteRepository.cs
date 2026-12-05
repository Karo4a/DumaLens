using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="BillTag"/>
/// </summary>
public interface IBillTagWriteRepository : IDbWriter<BillTag>
{
}