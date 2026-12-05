namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Изменение редакционного тега
/// </summary>
public class UpdateTagModel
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