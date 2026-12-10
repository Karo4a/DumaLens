using DumaLens.Entities.Contracts.Enums;
using DumaLens.Repositories.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Спецификация поиска голосований: все ссылки разрешены сервисом до идентификаторов
/// </summary>
public class VoteSearchSpec
{
    /// <summary>
    /// Текст полнотекстового запроса (обрезанный, непустой); null — без текстового фильтра
    /// </summary>
    /// <remarks>Поддерживается только PostgreSQL (ADR-1); на InMemory не используется</remarks>
    public string? Query { get; set; }

    /// <summary>
    /// Идентификатор созыва; null — без фильтра
    /// </summary>
    public Guid? ConvocationId { get; set; }

    /// <summary>
    /// Нижняя граница даты голосования (московская дата, включительно); null — без фильтра
    /// </summary>
    public DateOnly? DateFrom { get; set; }

    /// <summary>
    /// Верхняя граница даты голосования (московская дата, включительно); null — без фильтра
    /// </summary>
    public DateOnly? DateTo { get; set; }

    /// <summary>
    /// Идентификатор законопроекта; null — без фильтра
    /// </summary>
    public Guid? BillId { get; set; }

    /// <summary>
    /// Стадия голосования; null — без фильтра
    /// </summary>
    public VoteStage? Stage { get; set; }

    /// <summary>
    /// Исход голосования; null — без фильтра
    /// </summary>
    public VoteOutcome? Outcome { get; set; }

    /// <summary>
    /// Наличие результатов голосования; null — без фильтра
    /// </summary>
    public bool? HasResults { get; set; }

    /// <summary>
    /// Код отрасли законодательства (полный код `xxx.xxx.xxx`); null — без фильтра
    /// </summary>
    /// <remarks>
    /// Код верхнего уровня (`xxx.000.000`) фильтрует по вычисленному `TopCode`,
    /// остальные — точным совпадением кода (путь в карточке может быть неполным).
    /// </remarks>
    public string? LegalBranch { get; set; }

    /// <summary>
    /// Идентификатор тематического блока из справочника API Госдумы; null — без фильтра
    /// </summary>
    public int? ThematicBlockId { get; set; }

    /// <summary>
    /// Считать сводку по разделам отрасли (`summary=legalBranch`)
    /// </summary>
    public bool SummaryTopLevelBranch { get; set; }

    /// <summary>
    /// Минимальная экспертная важность законопроекта (0–10); null — без фильтра
    /// </summary>
    /// <remarks>
    /// Голосования без законопроекта в фильтр не попадают (05-architecture.md §3.4).
    /// </remarks>
    public decimal? MinExpertImportance { get; set; }

    /// <summary>
    /// Машинные имена тегов фильтра (не более 10); пусто — без фильтра
    /// </summary>
    /// <remarks>
    /// В выдаче участвуют только привязки approved у тегов active. Несколько тегов объединяются
    /// по ИЛИ, при <see cref="TagsModeAll"/> — по И.
    /// </remarks>
    public IReadOnlyCollection<string> TagSlugs { get; set; } = [];

    /// <summary>
    /// Все перечисленные теги должны присутствовать (tagsMode=all); иначе — хотя бы один
    /// </summary>
    public bool TagsModeAll { get; set; }

    /// <summary>
    /// Аспект тегов фильтра (дополнительное И); null — без ограничения аспекта
    /// </summary>
    public TagAspect? TagAspect { get; set; }

    /// <summary>
    /// Фракционные условия, объединяемые по И
    /// </summary>
    public IReadOnlyCollection<VoteFactionConditionSpec> FactionConditions { get; set; } = [];

    /// <summary>
    /// Сортировка выдачи (по умолчанию <see cref="VoteSearchSort.DateDesc"/>)
    /// </summary>
    public VoteSearchSort Sort { get; set; }

    /// <summary>
    /// Номер страницы (с 1); задаётся сервисом после валидации
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// Размер страницы; задаётся сервисом после валидации
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Не считать общее число совпадений (порционный экспорт: счётчик уже известен вызывающему)
    /// </summary>
    /// <remarks>
    /// Экономит COUNT по всей выборке на каждом запросе порции; при true в результате поиска
    /// <c>TotalCount</c> равен нулю и не должен использоваться для пагинации
    /// </remarks>
    public bool SkipCount { get; set; }
}