namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Результат применения правил автотегирования
/// </summary>
public class TagRuleApplyResultModel
{
    /// <summary>
    /// Режим замера без записи
    /// </summary>
    public bool DryRun { get; set; }

    /// <summary>
    /// Число обработанных законопроектов
    /// </summary>
    public int BillsScanned { get; set; }

    /// <summary>
    /// Число созданных pending-привязок
    /// </summary>
    public int CreatedBindings { get; set; }

    /// <summary>
    /// Число пропущенных совпадений (привязка уже существует)
    /// </summary>
    public int SkippedBindings { get; set; }

    /// <summary>
    /// Число привязок с уверенностью ниже порога
    /// </summary>
    public int BelowThreshold { get; set; }

    /// <summary>
    /// Число снятых автоматических привязок, у которых исчезло доказательство
    /// </summary>
    public int ResyncedBindings { get; set; }

    /// <summary>
    /// Число существующих привязок, у которых пересчитаны уверенность и число правил
    /// </summary>
    public int RecomputedBindings { get; set; }

    /// <summary>
    /// Строки по правилам
    /// </summary>
    public IReadOnlyCollection<TagRuleApplyItemModel> Rules { get; set; } = [];

    /// <summary>
    /// Итог по тегам
    /// </summary>
    public IReadOnlyCollection<TagRuleApplyTagModel> Tags { get; set; } = [];
}