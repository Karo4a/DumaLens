namespace DumaLens.Parsing.Contracts.Models;

/// <summary>
/// Официальные признаки законопроекта из паспортной таблицы карточки СОЗД
/// </summary>
/// <remarks>
/// Извлекаются только поля паспортной таблицы; тексты, авторы и события карточки не разбираются.
/// Отсутствующее поле остаётся null — это не ошибка разбора (18-initial-tags.md, §3).
/// </remarks>
public sealed class ParsedBillCard
{
    /// <summary>
    /// Отрасли законодательства: каждый уровень пути и каждое значение — отдельная строка
    /// </summary>
    public IReadOnlyCollection<ParsedLegalBranch> LegalBranches { get; set; } = [];

    /// <summary>
    /// Название тематического блока как в карточке (null, если строка отсутствует)
    /// </summary>
    public string? ThematicBlockName { get; set; }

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
}