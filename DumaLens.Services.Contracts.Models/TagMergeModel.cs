namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Объединение тега с целевым
/// </summary>
public class TagMergeModel
{
    /// <summary>
    /// Идентификатор целевого тега
    /// </summary>
    public Guid TargetId { get; set; }

    /// <summary>
    /// Причина объединения
    /// </summary>
    public string Reason { get; set; } = string.Empty;
}