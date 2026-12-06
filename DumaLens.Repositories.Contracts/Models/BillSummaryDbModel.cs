namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Краткая карточка законопроекта для личной коллекции и экспорта
/// </summary>
public class BillSummaryDbModel
{
    /// <summary>
    /// Номер законопроекта
    /// </summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>
    /// Экспертная важность
    /// </summary>
    public decimal? ExpertScore { get; set; }
}