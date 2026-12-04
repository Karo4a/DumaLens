using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="BillThematicBlock"/>
/// </summary>
public interface IBillThematicBlockWriteRepository : IDbWriter<BillThematicBlock>
{
}