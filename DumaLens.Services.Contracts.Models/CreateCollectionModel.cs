namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Создание личной коллекции
/// </summary>
public class CreateCollectionModel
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