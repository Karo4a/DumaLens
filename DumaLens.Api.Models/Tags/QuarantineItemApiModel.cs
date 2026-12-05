namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Карантинная запись импорта
/// </summary>
public class QuarantineItemApiModel
{
    /// <summary>
    /// Идентификатор записи
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Источник
    /// </summary>
    public string? Source { get; set; }

    /// <summary>
    /// Идентификатор голосования на сайте
    /// </summary>
    public long? SiteId { get; set; }

    /// <summary>
    /// Причина карантина
    /// </summary>
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Время добавления
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}