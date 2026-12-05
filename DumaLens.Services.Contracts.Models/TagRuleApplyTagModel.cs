namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Итог применения правил по тегу
/// </summary>
public class TagRuleApplyTagModel
{
    /// <summary>
    /// Машинное имя тега
    /// </summary>
    public string TagSlug { get; set; } = string.Empty;

    /// <summary>
    /// Название тега
    /// </summary>
    public string TagTitle { get; set; } = string.Empty;

    /// <summary>
    /// Число созданных привязок тега
    /// </summary>
    public int Created { get; set; }

    /// <summary>
    /// Признак экспериментального тега: привязки только pending
    /// </summary>
    public bool IsExperimental { get; set; }
}