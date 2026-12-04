using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="ClassifierCode"/>
/// </summary>
public interface IClassifierCodeWriteRepository : IDbWriter<ClassifierCode>
{
}