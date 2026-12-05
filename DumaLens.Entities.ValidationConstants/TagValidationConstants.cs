namespace DumaLens.Entities.ValidationConstants;

/// <summary>
/// Константы редакционных тегов, привязок, правил, аудита и исправлений
/// </summary>
public static class TagValidationConstants
{
    /// <summary>
    /// Версия словаря и правил начального набора
    /// </summary>
    public const string MethodVersion = "v1.2";

    /// <summary>
    /// Максимальная длина машинного имени тега
    /// </summary>
    public const int SlugMaxLength = 64;

    /// <summary>
    /// Максимальная длина названия тега
    /// </summary>
    public const int TitleMaxLength = 128;

    /// <summary>
    /// Максимальная длина определения тега
    /// </summary>
    public const int DescriptionMaxLength = 1024;

    /// <summary>
    /// Максимальная длина значения тональности
    /// </summary>
    public const int SentimentMaxLength = 32;

    /// <summary>
    /// Максимальная длина обоснования привязки
    /// </summary>
    public const int JustificationMaxLength = 512;

    /// <summary>
    /// Максимальная длина версии методики
    /// </summary>
    public const int MethodVersionMaxLength = 64;

    /// <summary>
    /// Максимальная длина шаблона правила
    /// </summary>
    public const int PatternMaxLength = 512;

    /// <summary>
    /// Максимальная длина поля применения правила
    /// </summary>
    public const int FieldMaxLength = 64;

    /// <summary>
    /// Максимальная длина причины действия
    /// </summary>
    public const int ReasonMaxLength = 512;

    /// <summary>
    /// Максимальная длина кода действия аудита
    /// </summary>
    public const int ActionMaxLength = 64;

    /// <summary>
    /// Максимальная длина роли в аудите
    /// </summary>
    public const int RoleMaxLength = 32;

    /// <summary>
    /// Максимальная длина строкового токена перечисления (статус, аспект, источник, статус исправления)
    /// </summary>
    public const int TokenMaxLength = 32;

    /// <summary>
    /// Максимальная длина типа объекта редакционного слоя
    /// </summary>
    public const int EntityTypeMaxLength = 64;

    /// <summary>
    /// Максимальная длина идентификатора объекта (Guid, номер законопроекта, id сайта)
    /// </summary>
    public const int EntityIdMaxLength = 128;

    /// <summary>
    /// Максимальная длина снимка до/после (JSON)
    /// </summary>
    public const int SnapshotMaxLength = 8192;

    /// <summary>
    /// Максимальное число тегов в одном фильтре поиска
    /// </summary>
    public const int TagsFilterMax = 10;

    /// <summary>
    /// Минимальная точность правила на выборке замера, ниже которой правило пересматривается
    /// </summary>
    public const double RulePrecisionTarget = 0.8;

    /// <summary>
    /// Размер выборки замера точности правил (число законопроектов)
    /// </summary>
    public const int RuleMeasurementSample = 100;

    /// <summary>
    /// Максимальная ширина контекстного окна правила в словах
    /// </summary>
    public const int ContextWindowMax = 8;

    /// <summary>
    /// Ширина контекстного окна по умолчанию
    /// </summary>
    public const int ContextWindowDefault = 3;

    /// <summary>
    /// Максимальное число основ контекста в одном правиле
    /// </summary>
    public const int ContextStemsMax = 32;

    /// <summary>
    /// Максимальная длина одной основы контекста
    /// </summary>
    public const int ContextStemMaxLength = 64;

    /// <summary>
    /// Вес правила по умолчанию
    /// </summary>
    public const decimal RuleWeightDefault = 1.0m;

    /// <summary>
    /// Порог уверенности, ниже которого автоматическая привязка не создаётся
    /// </summary>
    public const decimal BindingConfidenceMin = 0.5m;

    /// <summary>
    /// Базовая уверенность одного правила с весом 1
    /// </summary>
    public const decimal BindingConfidenceBase = 0.7m;

    /// <summary>
    /// Прибавка уверенности за каждое дополнительное правило тега
    /// </summary>
    public const decimal BindingConfidencePerRule = 0.2m;

    /// <summary>
    /// Прибавка уверенности за попадание в фокус-часть заголовка «(в части …)»
    /// </summary>
    public const decimal BindingConfidenceFocus = 0.15m;

    /// <summary>
    /// Номер страницы очереди по умолчанию
    /// </summary>
    public const int PageMin = 1;

    /// <summary>
    /// Размер страницы очереди по умолчанию
    /// </summary>
    public const int PageSizeDefault = 50;

    /// <summary>
    /// Минимальный размер страницы очереди
    /// </summary>
    public const int PageSizeMin = 1;

    /// <summary>
    /// Максимальный размер страницы очереди
    /// </summary>
    public const int PageSizeMax = 200;

    /// <summary>
    /// Максимальная длина значения исправления (заголовок, номер)
    /// </summary>
    public const int CorrectionValueMaxLength = 2048;

    /// <summary>
    /// Код действия аудита: создание тега
    /// </summary>
    public const string AuditTagCreate = "tag.create";

    /// <summary>
    /// Код действия аудита: изменение тега
    /// </summary>
    public const string AuditTagUpdate = "tag.update";

    /// <summary>
    /// Код действия аудита: объединение тегов
    /// </summary>
    public const string AuditTagMerge = "tag.merge";

    /// <summary>
    /// Код действия аудита: архивация тега
    /// </summary>
    public const string AuditTagArchive = "tag.archive";

    /// <summary>
    /// Код действия аудита: восстановление архивного тега
    /// </summary>
    public const string AuditTagRestore = "tag.restore";

    /// <summary>
    /// Код действия аудита: подтверждение привязки
    /// </summary>
    public const string AuditTagApprove = "tag.approve";

    /// <summary>
    /// Код действия аудита: отклонение привязки
    /// </summary>
    public const string AuditTagReject = "tag.reject";

    /// <summary>
    /// Код действия аудита: ручная привязка тега
    /// </summary>
    public const string AuditTagAttach = "tag.attach";

    /// <summary>
    /// Код действия аудита: создание правила автотегирования
    /// </summary>
    public const string AuditRuleCreate = "tag.rule.create";

    /// <summary>
    /// Код действия аудита: изменение правила автотегирования
    /// </summary>
    public const string AuditRuleUpdate = "tag.rule.update";

    /// <summary>
    /// Код действия аудита: применение правил
    /// </summary>
    public const string AuditRuleApply = "tag.rule.apply";

    /// <summary>
    /// Код действия аудита: снятие автоматической привязки, у которой исчезло доказательство
    /// </summary>
    public const string AuditRuleResync = "tag.rule.resync";

    /// <summary>
    /// Код действия аудита: применение исправления
    /// </summary>
    public const string AuditCorrectionApply = "correction.apply";

    /// <summary>
    /// Код действия аудита: откат исправления
    /// </summary>
    public const string AuditCorrectionRevert = "correction.revert";

    /// <summary>
    /// Тип объекта аудита: тег
    /// </summary>
    public const string EntityTag = "tag";

    /// <summary>
    /// Тип объекта аудита: привязка к законопроекту
    /// </summary>
    public const string EntityBillTag = "billTag";

    /// <summary>
    /// Тип объекта аудита: привязка к голосованию
    /// </summary>
    public const string EntityVoteTag = "voteTag";

    /// <summary>
    /// Тип объекта аудита: правило
    /// </summary>
    public const string EntityRule = "tagRule";

    /// <summary>
    /// Тип объекта аудита и исправлений: голосование
    /// </summary>
    public const string EntityVote = "vote";

    /// <summary>
    /// Поле исправления: каноническая стадия
    /// </summary>
    public const string CorrectionFieldStage = "stage";

    /// <summary>
    /// Поле исправления: номер законопроекта
    /// </summary>
    public const string CorrectionFieldBill = "bill";

    /// <summary>
    /// Поле исправления: заголовок
    /// </summary>
    public const string CorrectionFieldTitle = "title";
}