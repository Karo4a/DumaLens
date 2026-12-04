namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Раздел классификатора правовых актов для справочника API
/// </summary>
public class ClassifierSectionDbModel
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