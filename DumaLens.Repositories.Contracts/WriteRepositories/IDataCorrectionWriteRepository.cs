using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="DataCorrection"/>
/// </summary>
public interface IDataCorrectionWriteRepository : IDbWriter<DataCorrection>
{
}