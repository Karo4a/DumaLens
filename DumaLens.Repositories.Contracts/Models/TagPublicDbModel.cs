using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Публичная проекция тега со счётчиками привязок
/// </summary>
/// <remarks>
/// В публичный справочник попадают только active-теги, у которых есть хотя бы одна
/// привязка approved; счётчики считают approved-привязки с наследованием от законопроекта.
/// </remarks>
public class TagPublicDbModel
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
    /// Экспериментальный тег
    /// </summary>
    public bool IsExperimental { get; set; }

    /// <summary>
    /// Число законопроектов с approved-привязкой
    /// </summary>
    public int BillCount { get; set; }

    /// <summary>
    /// Число голосований с approved-привязкой (собственной или наследованной)
    /// </summary>
    public int VoteCount { get; set; }
}