namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Тематический блок законопроекта
/// </summary>
public class BillThematicBlockModel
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