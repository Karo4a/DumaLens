using DumaLens.Api.Models.Tags;

namespace DumaLens.Api.Models.Bills;

/// <summary>
/// Карточка законопроекта с хронологией голосований
/// </summary>
public class BillApiModel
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
    public BillClassificationApiModel Classification { get; set; } = new();

    /// <summary>
    /// Редакционные теги с approved-привязкой (отдельно от официальной классификации)
    /// </summary>
    public IReadOnlyCollection<TagApiModel> Tags { get; set; } = [];

    /// <summary>
    /// Экспертная важность (null — оценка не поставлена)
    /// </summary>
    public ImportanceApiModel? Importance { get; set; }

    /// <summary>
    /// Голосования по законопроекту в хронологическом порядке
    /// </summary>
    public IReadOnlyCollection<BillVoteApiModel> Votes { get; set; } = [];
}