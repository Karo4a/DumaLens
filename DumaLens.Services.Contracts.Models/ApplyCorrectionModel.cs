namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Применение исправления нормализации голосования
/// </summary>
public class ApplyCorrectionModel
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
    /// Новое значение (токен стадии, номер законопроекта или заголовок)
    /// </summary>
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Причина исправления
    /// </summary>
    public string Reason { get; set; } = string.Empty;
}