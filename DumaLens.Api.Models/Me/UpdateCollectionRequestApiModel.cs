namespace DumaLens.Api.Models.Me;

/// <summary>
/// Изменение личной коллекции
/// </summary>
public class UpdateCollectionRequestApiModel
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