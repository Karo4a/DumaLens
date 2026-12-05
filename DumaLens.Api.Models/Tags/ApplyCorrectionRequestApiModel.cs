namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Применение исправления нормализации
/// </summary>
public class ApplyCorrectionRequestApiModel
{
    /// <summary>
    /// Идентификатор голосования на сайте
    /// </summary>
    public long SiteId { get; set; }

    /// <summary>
    /// Поле: stage, bill или title
    /// </summary>
    public string Field { get; set; } = string.Empty;

    /// <summary>
    /// Новое значение
    /// </summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Причина исправления
    /// </summary>
    public string Reason { get; set; } = string.Empty;
}