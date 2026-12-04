namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Тематический блок законопроекта (проекция чтения)
/// </summary>
public class BillThematicBlockDbModel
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