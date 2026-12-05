using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="TagRule"/>
/// </summary>
public interface ITagRuleWriteRepository : IDbWriter<TagRule>
{
}