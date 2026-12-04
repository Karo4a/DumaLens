namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Карточка законопроекта с хронологией голосований
/// </summary>
public class BillCardModel
{
    /// <summary>
    /// Номер законопроекта
    /// </summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>
    /// Ссылка на карточку законопроекта в СОЗД
    /// </summary>
    public string SozdUrl { get; set; } = string.Empty;

    /// <summary>
    /// Официальная классификация СОЗД (пустые значения, если карточка не импортирована)
    /// </summary>
    public BillClassificationModel Classification { get; set; } = new();

    /// <summary>
    /// Голосования по законопроекту в хронологическом порядке
    /// </summary>
    public IReadOnlyCollection<BillVoteModel> Votes { get; set; } = [];
}