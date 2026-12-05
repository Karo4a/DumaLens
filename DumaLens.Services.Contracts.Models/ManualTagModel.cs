namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Ручная привязка тега Модератором
/// </summary>
public class ManualTagModel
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