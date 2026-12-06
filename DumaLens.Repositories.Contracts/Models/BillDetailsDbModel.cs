namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Карточка законопроекта с хронологией голосований
/// </summary>
public class BillDetailsDbModel
{
    /// <summary>
    /// Идентификатор законопроекта
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Номер законопроекта
    /// </summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>
    /// Голосования по законопроекту в хронологическом порядке
    /// </summary>
    public IReadOnlyCollection<BillVoteDbModel> Votes { get; set; } = [];

    /// <summary>
    /// Отрасли законодательства: каждый уровень пути и каждое значение — отдельная строка
    /// </summary>
    public IReadOnlyCollection<BillLegalBranchDbModel> LegalBranches { get; set; } = [];

    /// <summary>
    /// Тематический блок (null, если карточка поле не заполнила)
    /// </summary>
    public BillThematicBlockDbModel? ThematicBlock { get; set; }

    /// <summary>
    /// Форма, комитеты и примерная программа (null, если карточка не импортирована)
    /// </summary>
    public BillOfficialAttributesDbModel? OfficialAttributes { get; set; }

    /// <summary>
    /// Экспертная оценка важности (null, если оценка не поставлена)
    /// </summary>
    public BillImportanceDbModel? Importance { get; set; }
}