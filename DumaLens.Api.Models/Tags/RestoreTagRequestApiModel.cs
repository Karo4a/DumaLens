namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Восстановление архивного тега в действующие
/// </summary>
public class RestoreTagRequestApiModel
{
    /// <summary>
    /// Причина восстановления
    /// </summary>
    public string Reason { get; set; } = string.Empty;
}