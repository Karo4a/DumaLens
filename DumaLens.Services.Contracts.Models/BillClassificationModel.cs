namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Официальная классификация законопроекта (официальные признаки СОЗД)
/// </summary>
/// <remarks>
/// Отдельный слой от редакционных тегов: не проходит approve/reject, доступен гостю,
/// в интерфейсе показывается блоком «Официальная классификация» с источником и датой импорта.
/// </remarks>
public class BillClassificationModel
{
    /// <summary>
    /// Отрасли законодательства: каждый уровень пути и каждое значение — отдельная строка
    /// </summary>
    public IReadOnlyCollection<BillLegalBranchModel> LegalBranches { get; set; } = [];

    /// <summary>
    /// Тематический блок (null, если карточка поле не заполнила)
    /// </summary>
    public BillThematicBlockModel? ThematicBlock { get; set; }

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