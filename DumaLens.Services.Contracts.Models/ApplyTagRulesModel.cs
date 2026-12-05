namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Запуск применения правил автотегирования
/// </summary>
public class ApplyTagRulesModel
{
    /// <summary>
    /// Только показать совпадения, не создавать привязки (замер точности)
    /// </summary>
    public bool DryRun { get; set; }

    /// <summary>
    /// Ограничение числа законопроектов (0 — все); для замера точности — 100
    /// </summary>
    public int MaxBills { get; set; }

    /// <summary>
    /// Только указанные правила (null — все включённые)
    /// </summary>
    public IReadOnlyCollection<Guid>? RuleIds { get; set; }

    /// <summary>
    /// Снять автоматические привязки, у которых не осталось сработавших правил
    /// (pending и approved; ручные привязки не затрагиваются)
    /// </summary>
    public bool Resync { get; set; }

    /// <summary>
    /// Пересчитать уверенность и число правил у существующих pending-привязок
    /// (статусы не меняются; без флага существующие привязки не трогаются)
    /// </summary>
    public bool Recompute { get; set; }

    /// <summary>
    /// Порог уверенности, ниже которого привязка не создаётся
    /// </summary>
    public decimal MinConfidence { get; set; } = DumaLens.Entities.ValidationConstants.TagValidationConstants.BindingConfidenceMin;
}