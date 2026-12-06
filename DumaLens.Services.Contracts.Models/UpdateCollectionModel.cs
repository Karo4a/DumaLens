namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Изменение личной коллекции
/// </summary>
public class UpdateCollectionModel
{
    /// <summary>
    /// Название
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Описание
    /// </summary>
    public string? Description { get; set; }
}