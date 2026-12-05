namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Создание правила автотегирования
/// </summary>
public class CreateTagRuleRequestApiModel
{
    /// <summary>
    /// Машинное имя тега
    /// </summary>
    public string TagSlug { get; set; } = string.Empty;

    /// <summary>
    /// Шаблон регулярного выражения
    /// </summary>
    public string Pattern { get; set; } = string.Empty;

    /// <summary>
    /// Поле применения правила (Title)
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
}