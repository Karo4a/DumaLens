namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Голосование в очереди качества данных
/// </summary>
public class QualityVoteModel
{
    /// <summary>
    /// Идентификатор голосования на сайте
    /// </summary>
    public long SiteId { get; set; }

    /// <summary>
    /// Заголовок
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Каноническая стадия
    /// </summary>
    public string Stage { get; set; } = string.Empty;

    /// <summary>
    /// Исходный префикс стадии
    /// </summary>
    public string? StageRaw { get; set; }

    /// <summary>
    /// Номер законопроекта
    /// </summary>
    public string? BillNumber { get; set; }
}