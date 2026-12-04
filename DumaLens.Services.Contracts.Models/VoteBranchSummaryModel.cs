namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Раздел отрасли законодательства в сводке поиска
/// </summary>
public class VoteBranchSummaryModel
{
    /// <summary>
    /// Код верхнего раздела классификатора (первые три цифры)
    /// </summary>
    public string TopCode { get; set; } = string.Empty;

    /// <summary>
    /// Название раздела
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Число голосований в разделе (сумма может превышать общее число — отрасль многозначна)
    /// </summary>
    public int Count { get; set; }
}