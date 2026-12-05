using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="VoteTag"/>
/// </summary>
public interface IVoteTagWriteRepository : IDbWriter<VoteTag>
{
}