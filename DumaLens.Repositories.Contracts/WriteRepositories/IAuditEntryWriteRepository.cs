using DumaLens.Context.Contracts;
using DumaLens.Entities;

namespace DumaLens.Repositories.Contracts.WriteRepositories;

/// <summary>
/// Репозиторий записи сущности <see cref="AuditEntry"/>
/// </summary>
public interface IAuditEntryWriteRepository : IDbWriter<AuditEntry>
{
}