using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Проекция тега справочника
/// </summary>
public class TagDbModel
{
    /// <summary>
    /// Идентификатор тега
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Машинное имя тега
    /// </summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>
    /// Название тега
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Аспект разметки
    /// </summary>
    public TagAspect Aspect { get; set; }

    /// <summary>
    /// Тональность (только для аспекта assessment)
    /// </summary>
    public string? Sentiment { get; set; }

    /// <summary>
    /// Определение тега
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Статус тега
    /// </summary>
    public TagStatus Status { get; set; }

    /// <summary>
    /// Целевой тег объединения
    /// </summary>
    public Guid? MergedIntoTagId { get; set; }

    /// <summary>
    /// Экспериментальный тег
    /// </summary>
    public bool IsExperimental { get; set; }

    /// <summary>
    /// Дата создания
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Дата обновления
    /// </summary>
    public DateTimeOffset UpdatedAt { get; set; }
}