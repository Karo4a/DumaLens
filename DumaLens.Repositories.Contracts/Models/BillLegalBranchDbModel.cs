namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Отрасль законодательства законопроекта (проекция чтения)
/// </summary>
public class BillLegalBranchDbModel
{
    /// <summary>
    /// Код классификатора (null, если в карточке была только текстовая метка)
    /// </summary>
    public string? Code { get; set; }

    /// <summary>
    /// Код верхнего раздела (первые три цифры кода)
    /// </summary>
    public string? TopCode { get; set; }

    /// <summary>
    /// Название отрасли как в карточке
    /// </summary>
    public string RawLabel { get; set; } = string.Empty;
}