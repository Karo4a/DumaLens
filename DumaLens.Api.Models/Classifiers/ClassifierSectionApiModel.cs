namespace DumaLens.Api.Models.Classifiers;

/// <summary>
/// Раздел классификатора правовых актов
/// </summary>
public class ClassifierSectionApiModel
{
    /// <summary>
    /// Код раздела (например, 030.000.000)
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Название раздела
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Уровень кода: 1 — раздел, 2 — подраздел, 3 — третий уровень
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// Код родителя (null у раздела верхнего уровня)
    /// </summary>
    public string? ParentCode { get; set; }
}