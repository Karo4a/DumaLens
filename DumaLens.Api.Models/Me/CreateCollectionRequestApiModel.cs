namespace DumaLens.Api.Models.Me;

/// <summary>
/// Создание личной коллекции
/// </summary>
public class CreateCollectionRequestApiModel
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