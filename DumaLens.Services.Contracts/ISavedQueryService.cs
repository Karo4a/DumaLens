using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Сохранённые поисковые запросы исследователя (Э12)
/// </summary>
public interface ISavedQueryService
{
    /// <summary>
    /// Возвращает запросы владельца
    /// </summary>
    Task<IReadOnlyCollection<SavedQueryModel>> GetList(Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Создаёт запрос владельца
    /// </summary>
    Task<SavedQueryModel> Create(CreateSavedQueryModel model, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Изменяет запрос владельца (чужие запросы недоступны)
    /// </summary>
    Task<SavedQueryModel> Update(Guid id, UpdateSavedQueryModel model, Guid ownerId, CancellationToken cancellationToken);

    /// <summary>
    /// Удаляет (soft-delete) запрос владельца (чужие запросы недоступны)
    /// </summary>
    Task Delete(Guid id, Guid ownerId, CancellationToken cancellationToken);
}