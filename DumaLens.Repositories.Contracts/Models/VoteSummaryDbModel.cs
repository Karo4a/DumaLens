namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Краткая карточка голосования для личной коллекции и экспорта
/// </summary>
public class VoteSummaryDbModel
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
    /// Дата голосования в UTC (как хранится в базе)
    /// </summary>
    public DateTimeOffset VotedAt { get; set; }

    /// <summary>
    /// Историческое смещение московского времени на момент голосования, минуты
    /// </summary>
    public int UtcOffsetMinutes { get; set; }

    /// <summary>
    /// Номер законопроекта
    /// </summary>
    public string? BillNumber { get; set; }

    /// <summary>
    /// Стадия
    /// </summary>
    public Entities.Contracts.Enums.VoteStage Stage { get; set; }

    /// <summary>
    /// Итог
    /// </summary>
    public Entities.Contracts.Enums.VoteOutcome Outcome { get; set; }

    /// <summary>
    /// Экспертная важность законопроекта
    /// </summary>
    public decimal? ExpertScore { get; set; }
}