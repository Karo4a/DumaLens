namespace DumaLens.Api.Models.Bills;

/// <summary>
/// Отрасль законодательства законопроекта
/// </summary>
public class BillLegalBranchApiModel
{
    /// <summary>
    /// Код классификатора правовых актов (null, если в карточке была только текстовая метка)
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