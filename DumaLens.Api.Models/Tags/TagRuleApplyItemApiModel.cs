namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Результат применения одного правила
/// </summary>
public class TagRuleApplyItemApiModel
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
    /// Число совпавших заголовков
    /// </summary>
    public int Matches { get; set; }

    /// <summary>
    /// Число созданных привязок
    /// </summary>
    public int Created { get; set; }

    /// <summary>
    /// Примеры совпавших заголовков
    /// </summary>
    public IReadOnlyCollection<string> Samples { get; set; } = [];
}