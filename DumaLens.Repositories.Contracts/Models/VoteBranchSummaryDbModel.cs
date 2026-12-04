namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Раздел отрасли законодательства в сводке поиска
/// </summary>
public class VoteBranchSummaryDbModel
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
    /// Число голосований в разделе (голосование учитывается в каждом разделе своей отрасли)
    /// </summary>
    public int Count { get; set; }
}