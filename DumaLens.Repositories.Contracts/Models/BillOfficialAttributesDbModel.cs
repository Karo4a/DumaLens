namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Официальные атрибуты законопроекта (проекция чтения)
/// </summary>
public class BillOfficialAttributesDbModel
{
    /// <summary>
    /// Форма законопроекта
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
    /// Источник официальных признаков
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Дата и время импорта
    /// </summary>
    public DateTimeOffset ImportedAt { get; set; }
}