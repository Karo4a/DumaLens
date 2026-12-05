namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Текущий пользователь для аудита редакционного слоя
/// </summary>
public class CurrentUserModel
{
    /// <summary>
    /// Идентификатор пользователя
    /// </summary>
    public Guid UserId { get; set; }

    /// <summary>
    /// Роль пользователя (User/Moderator/Administrator)
    /// </summary>
    public string Role { get; set; } = string.Empty;
}