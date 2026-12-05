namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Архивация тега
/// </summary>
public class TagArchiveModel
{
    /// <summary>
    /// Причина архивации
    /// </summary>
    public string Reason { get; set; } = string.Empty;
}