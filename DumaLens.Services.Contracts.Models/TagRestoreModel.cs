namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Восстановление архивного тега в действующие
/// </summary>
public class TagRestoreModel
{
    /// <summary>
    /// Причина восстановления
    /// </summary>
    public string Reason { get; set; } = string.Empty;
}