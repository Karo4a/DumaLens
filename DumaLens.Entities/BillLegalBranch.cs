using DumaLens.Entities.Contracts;

namespace DumaLens.Entities;

/// <summary>
/// Отрасль законодательства законопроекта (официальный признак СОЗД)
/// </summary>
/// <remarks>
/// Каждый уровень пути в карточке — отдельная строка; значений у законопроекта может быть несколько.
/// Код может отсутствовать (старые карточки отдают только текст) — тогда сохраняется <see cref="RawLabel"/>.
/// Верхний раздел <see cref="TopCode"/> вычисляется из кода (первые три цифры), а не берётся
/// из карточки: путь в ней может прийти неполным.
/// </remarks>
public class BillLegalBranch : DbBaseEntity
{
    /// <summary>
    /// Идентификатор законопроекта
    /// </summary>
    public Guid BillId { get; set; }

    /// <summary>
    /// Код классификатора (null, если в карточке была только текстовая метка)
    /// </summary>
    public string? Code { get; set; }

    /// <summary>
    /// Название отрасли как в карточке
    /// </summary>
    public string RawLabel { get; set; } = string.Empty;

    /// <summary>
    /// Код верхнего раздела (первые три цифры кода; null без кода)
    /// </summary>
    public string? TopCode { get; set; }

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