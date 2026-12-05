namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Архивация тега
/// </summary>
public class ArchiveTagRequestApiModel
{
    /// <summary>
    /// Причина архивации
    /// </summary>
    public string Reason { get; set; } = string.Empty;
}