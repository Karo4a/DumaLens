namespace DumaLens.Api.Models.Bills;

/// <summary>
/// Тематический блок законопроекта
/// </summary>
public class BillThematicBlockApiModel
{
    /// <summary>
    /// Идентификатор тематики из справочника API Госдумы (null, если название не распознано)
    /// </summary>
    public int? TopicId { get; set; }

    /// <summary>
    /// Название тематического блока как в карточке
    /// </summary>
    public string TopicName { get; set; } = string.Empty;
}