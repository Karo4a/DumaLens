namespace DumaLens.Entities;

/// <summary>
/// Официальные атрибуты законопроекта из паспортной таблицы СОЗД
/// </summary>
/// <remarks>
/// Форма, ответственный и профильный комитеты, принадлежность к примерной программе.
/// Значения сохраняются строкой целиком: запятые в названиях комитетов не являются разделителем
/// (в проверенных карточках комитет указан одним значением).
/// </remarks>
public class BillOfficialAttribute
{
    /// <summary>
    /// Идентификатор законопроекта (первичный ключ)
    /// </summary>
    public Guid BillId { get; set; }

    /// <summary>
    /// Форма законопроекта (например, «Федеральный закон»)
    /// </summary>
    public string? Form { get; set; }

    /// <summary>
    /// Ответственный комитет (строка целиком)
    /// </summary>
    public string? ResponsibleCommittee { get; set; }

    /// <summary>
    /// Профильный комитет (строка целиком)
    /// </summary>
    public string? ProfileCommittee { get; set; }

    /// <summary>
    /// Принадлежность к примерной программе
    /// </summary>
    public string? ProgramMembership { get; set; }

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