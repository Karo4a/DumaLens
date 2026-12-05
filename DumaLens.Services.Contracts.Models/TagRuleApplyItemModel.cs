namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Результат применения одного правила
/// </summary>
public class TagRuleApplyItemModel
{
    /// <summary>
    /// Идентификатор правила
    /// </summary>
    public Guid RuleId { get; set; }

    /// <summary>
    /// Машинное имя тега
    /// </summary>
    public string TagSlug { get; set; } = string.Empty;

    /// <summary>
    /// Название тега
    /// </summary>
    public string TagTitle { get; set; } = string.Empty;

    /// <summary>
    /// Шаблон правила
    /// </summary>
    public string Pattern { get; set; } = string.Empty;

    /// <summary>
    /// Число совпавших заголовков законопроектов
    /// </summary>
    public int Matches { get; set; }

    /// <summary>
    /// Число созданных привязок
    /// </summary>
    public int Created { get; set; }

    /// <summary>
    /// Примеры совпавших заголовков (не более трёх)
    /// </summary>
    public IReadOnlyCollection<string> Samples { get; set; } = [];
}