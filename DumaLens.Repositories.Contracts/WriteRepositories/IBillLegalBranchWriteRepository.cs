using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="BillLegalBranch"/>
/// </summary>
public interface IBillLegalBranchWriteRepository : IDbWriter<BillLegalBranch>
{
}