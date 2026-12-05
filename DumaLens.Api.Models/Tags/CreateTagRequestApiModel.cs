namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Создание редакционного тега
/// </summary>
public class CreateTagRequestApiModel
{
    /// <summary>
    /// Машинное имя тега
    /// </summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>
    /// Название тега
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Аспект разметки: instrument, subject или direction
    /// </summary>
    public string Aspect { get; set; } = string.Empty;

    /// <summary>
    /// Определение тега
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Экспериментальный тег (автоприменение правил запрещено)
    /// </summary>
    public bool IsExperimental { get; set; }
}