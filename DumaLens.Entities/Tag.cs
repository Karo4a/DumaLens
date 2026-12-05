using DumaLens.Entities.Contracts;
using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Entities;

/// <summary>
/// Редакционный тег справочника
/// </summary>
/// <remarks>
/// Тег ставится на законопроект, голосования наследуют его через <see cref="Vote.BillId"/>;
/// отдельные привязки к голосованию — только для процедурных голосований без законопроекта.
/// Стартовый набор — 15 тегов, три экспериментальных привязываются только вручную
/// (18-initial-tags.md, §5.2). Физического удаления нет: статусы и объединение сохраняют историю.
/// </remarks>
public class Tag : DbBaseEntity
{
    /// <summary>
    /// Машинное имя тега (латиница, дефисы), используется в фильтрах API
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
    /// Тональность (заполняется только для аспекта assessment; в Э11 — null)
    /// </summary>
    public string? Sentiment { get; set; }

    /// <summary>
    /// Определение тега
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Статус тега в справочнике
    /// </summary>
    public TagStatus Status { get; set; }

    /// <summary>
    /// Целевой тег объединения (заполняется только для статуса merged)
    /// </summary>
    public Guid? MergedIntoTagId { get; set; }

    /// <summary>
    /// Экспериментальный тег: до замера точности правил привязывается только вручную
    /// </summary>
    public bool IsExperimental { get; set; }
}