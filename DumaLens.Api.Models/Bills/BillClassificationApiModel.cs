namespace DumaLens.Api.Models.Bills;

/// <summary>
/// Официальная классификация законопроекта (официальные признаки СОЗД)
/// </summary>
public class BillClassificationApiModel
{
    /// <summary>
    /// Отрасли законодательства: каждый уровень пути и каждое значение — отдельная строка
    /// </summary>
    public IReadOnlyCollection<BillLegalBranchApiModel> LegalBranches { get; set; } = [];

    /// <summary>
    /// Тематический блок (null, если карточка поле не заполнила)
    /// </summary>
    public BillThematicBlockApiModel? ThematicBlock { get; set; }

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
    /// Источник официальных признаков (null, если карточка не импортирована)
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    /// Дата и время импорта официальных признаков
    /// </summary>
    public DateTimeOffset? ImportedAt { get; set; }
}