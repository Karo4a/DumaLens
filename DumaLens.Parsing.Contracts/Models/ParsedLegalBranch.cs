namespace DumaLens.Parsing.Contracts.Models;

/// <summary>
/// Отрасль законодательства из паспортной таблицы карточки СОЗД
/// </summary>
/// <remarks>
/// Код может отсутствовать: старые карточки отдают только текстовую метку. Верхний раздел
/// вычисляется из кода (первые три цифры), а не берётся из карточки — путь в ней бывает неполным.
/// </remarks>
public sealed class ParsedLegalBranch
{
    /// <summary>
    /// Код классификатора правовых актов (null, если в карточке была только текстовая метка)
    /// </summary>
    public string? Code { get; set; }

    /// <summary>
    /// Название отрасли как в карточке (без кода)
    /// </summary>
    public string RawLabel { get; set; } = string.Empty;

    /// <summary>
    /// Код верхнего раздела (первые три цифры кода; null без кода)
    /// </summary>
    public string? TopCode { get; set; }
}