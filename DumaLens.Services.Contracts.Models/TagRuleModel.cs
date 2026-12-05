namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Правило автотегирования в модели сервиса
/// </summary>
public class TagRuleModel
{
    /// <summary>
    /// Идентификатор правила
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Идентификатор тега
    /// </summary>
    public Guid TagId { get; set; }

    /// <summary>
    /// Машинное имя тега
    /// </summary>
    public string TagSlug { get; set; } = string.Empty;

    /// <summary>
    /// Название тега
    /// </summary>
    public string TagTitle { get; set; } = string.Empty;

    /// <summary>
    /// Экспериментальный тег (автоприменение запрещено)
    /// </summary>
    public bool IsExperimental { get; set; }

    /// <summary>
    /// Шаблон регулярного выражения
    /// </summary>
    public string Pattern { get; set; } = string.Empty;

    /// <summary>
    /// Поле применения правила
    /// </summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>
    /// Исключение: если шаблон найден в заголовке, правило не срабатывает
    /// </summary>
    public string? ExcludePattern { get; set; }

    /// <summary>
    /// Основы предметных слов для контекстного окна (null — контекст не требуется)
    /// </summary>
    public IReadOnlyCollection<string>? ContextStems { get; set; }

    /// <summary>
    /// Ширина контекстного окна в словах
    /// </summary>
    public int ContextWindow { get; set; }

    /// <summary>
    /// Вес правила при агрегации уверенности (0–1)
    /// </summary>
    public decimal Weight { get; set; } = 1.0m;

    /// <summary>
    /// Правило включено
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Версия методики
    /// </summary>
    public string MethodVersion { get; set; } = string.Empty;

    /// <summary>
    /// Когда правило применялось последний раз
    /// </summary>
    public DateTimeOffset? LastRunAt { get; set; }
}