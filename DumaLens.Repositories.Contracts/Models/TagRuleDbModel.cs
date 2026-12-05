using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Проекция правила автотегирования
/// </summary>
public class TagRuleDbModel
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
    public bool TagIsExperimental { get; set; }

    /// <summary>
    /// Статус тега: правила merged/archived тегов не применяются (18-initial-tags.md, §5.2)
    /// </summary>
    public TagStatus TagStatus { get; set; }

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
    /// Вес правила при агрегации уверенности
    /// </summary>
    public decimal Weight { get; set; }

    /// <summary>
    /// Поле применения правила
    /// </summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>
    /// Правило включено
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Автор правила
    /// </summary>
    public Guid? CreatedBy { get; set; }

    /// <summary>
    /// Когда правило применялось последний раз
    /// </summary>
    public DateTimeOffset? LastRunAt { get; set; }

    /// <summary>
    /// Версия методики
    /// </summary>
    public string MethodVersion { get; set; } = string.Empty;

    /// <summary>
    /// Дата создания
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Дата обновления
    /// </summary>
    public DateTimeOffset UpdatedAt { get; set; }
}