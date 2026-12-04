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
}