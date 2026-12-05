namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Изменение редакционного тега
/// </summary>
public class UpdateTagRequestApiModel
{
    /// <summary>
    /// Название тега
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Определение тега
    /// </summary>
    public string? Description { get; set; }
}