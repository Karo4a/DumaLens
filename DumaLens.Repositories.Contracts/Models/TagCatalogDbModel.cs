using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Проекция тега для модераторского справочника со счётчиками всех статусов
/// </summary>
public class TagCatalogDbModel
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
    /// Число approved-привязок к законопроектам
    /// </summary>
    public int BillCount { get; set; }

    /// <summary>
    /// Число approved-привязок к голосованиям (собственных и наследованных)
    /// </summary>
    public int VoteCount { get; set; }

    /// <summary>
    /// Число привязок pending
    /// </summary>
    public int PendingCount { get; set; }
}