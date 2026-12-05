using DumaLens.Entities;
using DumaLens.Repositories.Contracts.Models;

namespace DumaLens.Repositories.Contracts.ReadRepositories;

/// <summary>
/// Репозиторий чтения редакционного слоя: справочник тегов, привязки, очередь модерации,
/// правила автотегирования, журнал аудита, карантин и исправления
/// </summary>
/// <remarks>
/// Публичный справочник отдаёт только active-теги с approved-привязками; счётчики считаются
/// до пагинации и с наследованием от законопроекта. Официальные признаки СОЗД сюда не входят.
/// </remarks>
public interface ITagReadRepository
{
    /// <summary>
    /// Возвращает публичный справочник: active-теги с хотя бы одной approved-привязкой и счётчиками
    /// </summary>
    Task<IReadOnlyCollection<TagPublicDbModel>> GetPublicTags(CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает модераторский справочник всех тегов (active, merged, archived) со счётчиками
    /// </summary>
    Task<IReadOnlyCollection<TagCatalogDbModel>> GetCatalog(CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает тег по идентификатору
    /// </summary>
    Task<TagDbModel?> GetById(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает тег по машинному имени
    /// </summary>
    Task<TagDbModel?> GetBySlug(string slug, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает теги (включая merged/archived) по идентификаторам
    /// </summary>
    Task<IReadOnlyCollection<TagDbModel>> GetByIds(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает approved-привязки active-тегов законопроекта
    /// </summary>
    Task<IReadOnlyCollection<TagDbModel>> GetApprovedTagsForBill(Guid billId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает approved-привязки active-тегов голосования: собственные и унаследованные от законопроекта
    /// </summary>
    Task<IReadOnlyCollection<TagDbModel>> GetApprovedTagsForVote(Guid voteId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает утверждённые теги для набора голосований (свои и унаследованные от законопроекта)
    /// </summary>
    /// <param name="voteIds">Идентификаторы голосований</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<TagDbModel>>> GetApprovedTagsForVotes(IReadOnlyCollection<Guid> voteIds, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает очередь модерации: pending-привязки к законопроектам и голосованиям
    /// </summary>
    /// <param name="query">Страница и фильтры очереди</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<(IReadOnlyCollection<TagQueueItemDbModel> Items, int TotalCount)> GetPendingQueue(TagQueueQueryDbModel query, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает привязку тега к законопроекту со всеми полями (для изменения статуса)
    /// </summary>
    Task<BillTag?> GetBillBinding(Guid billId, Guid tagId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает привязку тега к голосованию со всеми полями (для изменения статуса)
    /// </summary>
    Task<VoteTag?> GetVoteBinding(Guid voteId, Guid tagId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает все привязки тега к законопроектам (для объединения)
    /// </summary>
    Task<IReadOnlyCollection<BillTag>> GetBillBindings(Guid tagId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает все привязки тега к голосованиям (для объединения)
    /// </summary>
    Task<IReadOnlyCollection<VoteTag>> GetVoteBindings(Guid tagId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает правила автотегирования с подписями тегов
    /// </summary>
    Task<IReadOnlyCollection<TagRuleDbModel>> GetRules(CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает правило по идентификатору
    /// </summary>
    Task<TagRuleDbModel?> GetRuleById(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает законопроекты с голосованиями (пары «законопроект — заголовок») для автоприменения правил
    /// </summary>
    /// <param name="maxBills">Ограничение числа законопроектов (0 — все)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<IReadOnlyCollection<BillTitleDbModel>> GetBillTitles(int maxBills, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает существующие привязки тегов к законопроектам для набора тегов (идемпотентность правил)
    /// </summary>
    Task<IReadOnlyCollection<BillTag>> GetBillBindings(IReadOnlyCollection<Guid> tagIds, CancellationToken cancellationToken);


    /// <summary>
    /// Возвращает более позднюю применённую коррекцию того же объекта и поля (защита отката от затирания)
    /// </summary>
    Task<DataCorrection?> GetLaterAppliedCorrection(DataCorrection correction, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает страницу журнала аудита
    /// </summary>
    /// <param name="page">Номер страницы (с 1)</param>
    /// <param name="pageSize">Размер страницы</param>
    /// <param name="entityType">Фильтр по типу объекта (null — все)</param>
    /// <param name="action">Фильтр по коду действия (null — все)</param>
    /// <param name="from">Начало периода по дате записи (null — без ограничения)</param>
    /// <param name="to">Конец периода по дате записи (null — без ограничения)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<(IReadOnlyCollection<TagAuditDbModel> Items, int TotalCount)> GetAuditPage(int page, int pageSize, string? entityType, string? action, DateOnly? from, DateOnly? to, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает номера законопроектов по идентификаторам
    /// </summary>
    /// <param name="billIds">Идентификаторы законопроектов</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<IReadOnlyDictionary<Guid, string>> GetBillNumbers(IReadOnlyCollection<Guid> billIds, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает названия тегов по идентификаторам
    /// </summary>
    /// <param name="tagIds">Идентификаторы тегов</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<IReadOnlyDictionary<Guid, string>> GetTagTitles(IReadOnlyCollection<Guid> tagIds, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает идентификаторы голосований на сайте по внутренним идентификаторам
    /// </summary>
    /// <param name="voteIds">Идентификаторы голосований</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<IReadOnlyDictionary<Guid, long>> GetVoteSiteIds(IReadOnlyCollection<Guid> voteIds, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает карантин импорта для экрана качества (последние записи)
    /// </summary>
    Task<IReadOnlyCollection<TagQuarantineDbModel>> GetQuarantine(int limit, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает голосования с нераспознанной стадией для экрана качества
    /// </summary>
    Task<IReadOnlyCollection<TagQualityVoteDbModel>> GetStageUnknownVotes(int limit, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает голосование для исправления нормализации
    /// </summary>
    Task<VoteCorrectionDbModel?> GetVoteForCorrection(long siteId, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает исправления нормализации (последние записи)
    /// </summary>
    Task<IReadOnlyCollection<TagCorrectionDbModel>> GetCorrections(int limit, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает исправление по идентификатору
    /// </summary>
    Task<DataCorrection?> GetCorrectionById(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Возвращает голосование со всеми скалярными полями для правки редакционного слоя
    /// </summary>
    /// <param name="siteId">Идентификатор голосования на сайте</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<Vote?> GetVoteEntityForEdit(long siteId, CancellationToken cancellationToken);
}