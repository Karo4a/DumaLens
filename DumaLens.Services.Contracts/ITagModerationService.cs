using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Редакционный слой: справочник тегов, привязки и очередь модерации
/// </summary>
/// <remarks>
/// Все операции изменения выполняет Модератор (или Администратор по иерархии); каждая
/// операция пишет запись журнала аудита. Физического удаления нет.
/// </remarks>
public interface ITagModerationService
{
    /// <summary>
    /// Возвращает справочник всех тегов и очередь pending-привязок
    /// </summary>
    Task<TagModerationPageModel> GetCatalog(TagQueueQueryModel query, CancellationToken cancellationToken);

    /// <summary>
    /// Создаёт тег
    /// </summary>
    Task<TagModel> Create(CreateTagModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Переименовывает тег и меняет определение
    /// </summary>
    Task<TagModel> Update(Guid id, UpdateTagModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Объединяет тег с целевым: привязки копируются без дублей, старый тег получает merged
    /// </summary>
    Task<TagModel> Merge(Guid id, TagMergeModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Архивирует тег: привязки остаются в истории и вне публичной части
    /// </summary>
    Task<TagModel> Archive(Guid id, TagArchiveModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Восстанавливает архивный тег в действующие (объединённый тег не восстанавливается)
    /// </summary>
    Task<TagModel> Restore(Guid id, TagRestoreModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Подтверждает привязку из очереди
    /// </summary>
    Task ApproveBinding(TagBindingDecisionModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Отклоняет привязку из очереди с причиной
    /// </summary>
    Task RejectBinding(TagBindingDecisionModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Ручная привязка тега к законопроекту (сразу approved, с аудитом)
    /// </summary>
    Task AttachToBill(string billNumber, ManualTagModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Ручная привязка тега к голосованию (сразу approved, с аудитом)
    /// </summary>
    Task AttachToVote(long siteId, ManualTagModel model, CurrentUserModel user, CancellationToken cancellationToken);
}