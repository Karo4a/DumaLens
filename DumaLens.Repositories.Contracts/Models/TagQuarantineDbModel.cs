namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Карантинная запись импорта в очереди качества данных
/// </summary>
public class TagQuarantineDbModel
{
    /// <summary>
    /// Идентификатор записи
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Файл архива или URL источника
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
    /// Время добавления в карантин
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}