namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Запуск применения правил автотегирования
/// </summary>
public class ApplyTagRulesRequestApiModel
{
    /// <summary>
    /// Только показать совпадения, не создавать привязки
    /// </summary>
    public bool DryRun { get; set; }

    /// <summary>
    /// Ограничение числа законопроектов (0 — все)
    /// </summary>
    public int MaxBills { get; set; }

    /// <summary>
    /// Только указанные правила (null — все включённые)
    /// </summary>
    public IReadOnlyCollection<Guid>? RuleIds { get; set; }

    /// <summary>
    /// Снять автоматические привязки, у которых не осталось сработавших правил
    /// </summary>
    public bool Resync { get; set; }

    /// <summary>
    /// Пересчитать уверенность и число правил у существующих pending-привязок
    /// </summary>
    public bool Recompute { get; set; }

    /// <summary>
    /// Порог уверенности, ниже которого привязка не создаётся (по умолчанию — порог приёмки)
    /// </summary>
    public decimal MinConfidence { get; set; } = DumaLens.Entities.ValidationConstants.TagValidationConstants.BindingConfidenceMin;
}