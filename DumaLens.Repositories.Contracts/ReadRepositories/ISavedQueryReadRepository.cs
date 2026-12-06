using DumaLens.Repositories.Contracts.Models;

namespace DumaLens.Repositories.Contracts.ReadRepositories;

/// <summary>
/// Репозиторий чтения сохранённых поисковых запросов
/// </summary>
public interface ISavedQueryReadRepository
{
    /// <summary>
    /// Возвращает запросы владельца (новые изменения первыми)
    /// </summary>
    Task<IReadOnlyCollection<SavedQueryDbModel>> GetByOwner(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает запрос по идентификатору без проверки владельца (проверка — в сервисе)
    /// </summary>
    Task<SavedQueryDbModel?> GetById(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает запрос владельца с указанным названием (проверка уникальности)
    /// </summary>
    Task<SavedQueryDbModel?> GetByOwnerAndName(Guid ownerId, string name, CancellationToken cancellationToken);
}