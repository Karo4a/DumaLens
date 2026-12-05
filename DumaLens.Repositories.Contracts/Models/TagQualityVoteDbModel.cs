using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Голосование в очереди качества данных
/// </summary>
public class TagQualityVoteDbModel
{
    /// <summary>
    /// Идентификатор голосования
    /// </summary>
    public Guid Id { get; set; }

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
    public VoteStage Stage { get; set; }

    /// <summary>
    /// Исходный префикс стадии
    /// </summary>
    public string? StageRaw { get; set; }

    /// <summary>
    /// Номер законопроекта (null — номер не привязан)
    /// </summary>
    public string? BillNumber { get; set; }
}