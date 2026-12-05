using DumaLens.Entities.Contracts;

namespace DumaLens.Entities;

/// <summary>
/// Правило автотегирования: регулярное выражение по нормализованному заголовку
/// </summary>
/// <remarks>
/// Правило обязано быть объяснимым: результат применения сохраняет сам шаблон и фрагмент
/// заголовка в обосновании привязки. Регулярное выражение компилируется с таймаутом —
/// защита от катастрофического перебора на сотнях тысяч заголовков.
/// <para>
/// Условия применяются по порядку: исключение <see cref="ExcludePattern"/> (если шаблон
/// найден в заголовке, правило не срабатывает) → якорь <see cref="Pattern"/> → контекстное
/// окно <see cref="ContextStems"/> шириной <see cref="ContextWindow"/> слов.
/// </para>
/// </remarks>
public class TagRule : DbBaseEntity
{
    /// <summary>
    /// Тег, который ставит правило
    /// </summary>
    public Guid TagId { get; set; }

    /// <summary>
    /// Шаблон регулярного выражения
    /// </summary>
    public string Pattern { get; set; } = string.Empty;

    /// <summary>
    /// Исключение: если шаблон найден в заголовке, правило не срабатывает
    /// </summary>
    public string? ExcludePattern { get; set; }

    /// <summary>
    /// Основы предметных слов для контекстного окна (null — контекст не требуется)
    /// </summary>
    public string[]? ContextStems { get; set; }

    /// <summary>
    /// Ширина контекстного окна в словах
    /// </summary>
    public int ContextWindow { get; set; }

    /// <summary>
    /// Вес правила при агрегации уверенности (0–1)
    /// </summary>
    public decimal Weight { get; set; }

    /// <summary>
    /// Поле, к которому применяется правило (в Э11 — Title)
    /// </summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>
    /// Правило включено
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Автор правила (null — начальный набор)
    /// </summary>
    public Guid? CreatedBy { get; set; }

    /// <summary>
    /// Когда правило применялось последний раз
    /// </summary>
    public DateTimeOffset? LastRunAt { get; set; }

    /// <summary>
    /// Версия словаря/правил
    /// </summary>
    public string MethodVersion { get; set; } = string.Empty;

    /// <summary>
    /// Тег
    /// </summary>
    public Tag Tag { get; set; } = null!;
}