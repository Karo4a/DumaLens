using DumaLens.Entities.ValidationConstants;

namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Запрос поиска голосований
/// </summary>
/// <remarks>
/// Стадия, исход, сортировка и фракционные токены передаются строками контракта API
/// и валидируются сервисом (неизвестные токены — ошибка валидации, а не привязки модели).
/// </remarks>
public class VoteSearchQueryModel
{
    /// <summary>
    /// Текстовый запрос (полнотекстовый поиск, websearch-синтаксис); null — без текстового фильтра
    /// </summary>
    public string? Query { get; set; }

    /// <summary>
    /// Номер созыва (1–9); null — без фильтра
    /// </summary>
    public int? Convocation { get; set; }

    /// <summary>
    /// Нижняя граница даты голосования (московская дата, включительно); null — без фильтра
    /// </summary>
    public DateOnly? DateFrom { get; set; }

    /// <summary>
    /// Верхняя граница даты голосования (московская дата, включительно); null — без фильтра
    /// </summary>
    public DateOnly? DateTo { get; set; }

    /// <summary>
    /// Точный номер законопроекта; null — без фильтра
    /// </summary>
    public string? BillNumber { get; set; }

    /// <summary>
    /// Стадия голосования (имя перечисления VoteStage, регистронезависимо); null — без фильтра
    /// </summary>
    public string? Stage { get; set; }

    /// <summary>
    /// Исход голосования (accepted/rejected/unknown, регистронезависимо); null — без фильтра
    /// </summary>
    public string? Outcome { get; set; }

    /// <summary>
    /// Наличие результатов голосования; null — по умолчанию true при фракционных условиях, иначе без фильтра
    /// </summary>
    public bool? HasResults { get; set; }

    /// <summary>
    /// Код отрасли законодательства (полный код, например 030.000.000); null — без фильтра
    /// </summary>
    /// <remarks>Код верхнего уровня фильтрует по вычисленному разделу (TopCode)</remarks>
    public string? LegalBranch { get; set; }

    /// <summary>
    /// Идентификатор тематического блока из справочника API Госдумы; null — без фильтра
    /// </summary>
    public int? ThematicBlock { get; set; }

    /// <summary>
    /// Машинные имена редакционных тегов (не более 10); пусто — без фильтра
    /// </summary>
    /// <remarks>Несколько тегов объединяются по ИЛИ, TagsMode=all — по И</remarks>
    public IReadOnlyCollection<string> Tags { get; set; } = [];

    /// <summary>
    /// Режим объединения тегов: all — все перечисленные, любой другой/null — хотя бы один
    /// </summary>
    public string? TagsMode { get; set; }

    /// <summary>
    /// Аспект тегов фильтра (instrument/subject/direction); null — без ограничения аспекта
    /// </summary>
    public string? TagAspect { get; set; }

    /// <summary>
    /// Сводка по разделам отрасли (единственный поддерживаемый токен — legalBranch); null — без сводки
    /// </summary>
    public string? Summary { get; set; }

    /// <summary>
    /// Минимальная экспертная важность законопроекта (0–10); null — без фильтра
    /// </summary>
    public decimal? MinExpertImportance { get; set; }

    /// <summary>
    /// Сортировка (dateDesc/dateAsc/relevance/acceptCountDesc); null — dateDesc
    /// </summary>
    public string? Sort { get; set; }

    /// <summary>
    /// Номер страницы (с 1)
    /// </summary>
    public int Page { get; set; } = VoteSearchValidationConstants.PageMin;

    /// <summary>
    /// Размер страницы (1–100)
    /// </summary>
    public int PageSize { get; set; } = VoteSearchValidationConstants.PageSizeDefault;

    /// <summary>
    /// Фракционные условия, объединяемые по И (не более 10)
    /// </summary>
    public IReadOnlyCollection<FactionConditionQueryModel> FactionConditions { get; set; } = [];
}