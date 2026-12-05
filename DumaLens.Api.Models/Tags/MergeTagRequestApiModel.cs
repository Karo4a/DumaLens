namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Объединение тега с целевым
/// </summary>
public class MergeTagRequestApiModel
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