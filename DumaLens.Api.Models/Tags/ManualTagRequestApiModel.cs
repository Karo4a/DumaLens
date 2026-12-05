namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Ручная привязка тега
/// </summary>
public class ManualTagRequestApiModel
{
    /// <summary>
    /// Машинное имя тега
    /// </summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>
    /// Обоснование привязки
    /// </summary>
    public string? Justification { get; set; }
}