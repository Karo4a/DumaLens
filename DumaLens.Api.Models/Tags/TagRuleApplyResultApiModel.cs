namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Результат применения правил автотегирования
/// </summary>
public class TagRuleApplyResultApiModel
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
    /// Число снятых автоматических привязок с исчезнувшим доказательством
    /// </summary>
    public int ResyncedBindings { get; set; }

    /// <summary>
    /// Строки по правилам
    /// </summary>
    public IReadOnlyCollection<TagRuleApplyItemApiModel> Rules { get; set; } = [];
}