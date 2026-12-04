using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="BillOfficialAttribute"/>
/// </summary>
public interface IBillOfficialAttributeWriteRepository : IDbWriter<BillOfficialAttribute>
{
}