namespace DumaLens.Entities;

/// <summary>
/// Тематический блок законопроекта (официальный признак СОЗД)
/// </summary>
/// <remarks>
/// Поле однозначное и не всегда заполнено: у части карточек строки тематического блока нет.
/// Название хранится как в карточке; <see cref="TopicId"/> — идентификатор из справочника
/// шести тематик API Госдумы (62698–62703), при неизвестном названии — null.
/// </remarks>
public class BillThematicBlock
{
    /// <summary>
    /// Идентификатор законопроекта (первичный ключ)
    /// </summary>
    public Guid BillId { get; set; }

    /// <summary>
    /// Идентификатор тематики из справочника API Госдумы (null, если название не распознано)
    /// </summary>
    public int? TopicId { get; set; }

    /// <summary>
    /// Название тематического блока как в карточке
    /// </summary>
    public string TopicName { get; set; } = string.Empty;

    /// <summary>
    /// Источник официального признака
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Дата и время импорта строки
    /// </summary>
    public DateTimeOffset ImportedAt { get; set; }

    /// <summary>
    /// Законопроект
    /// </summary>
    public Bill Bill { get; set; } = null!;
}