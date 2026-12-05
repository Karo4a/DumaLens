namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Редакционный тег в модели сервиса
/// </summary>
public class TagModel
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
    /// Аспект разметки (instrument/subject/direction/assessment)
    /// </summary>
    public string Aspect { get; set; } = string.Empty;

    /// <summary>
    /// Тональность (только для аспекта assessment)
    /// </summary>
    public string? Sentiment { get; set; }

    /// <summary>
    /// Определение тега
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Статус тега (active/merged/archived)
    /// </summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>
    /// Целевой тег объединения
    /// </summary>
    public Guid? MergedIntoTagId { get; set; }

    /// <summary>
    /// Экспериментальный тег
    /// </summary>
    public bool IsExperimental { get; set; }

    /// <summary>
    /// Число approved-привязок к законопроектам
    /// </summary>
    public int BillCount { get; set; }

    /// <summary>
    /// Число голосований с approved-привязкой (собственной или наследованной)
    /// </summary>
    public int VoteCount { get; set; }

    /// <summary>
    /// Число привязок pending
    /// </summary>
    public int PendingCount { get; set; }
}