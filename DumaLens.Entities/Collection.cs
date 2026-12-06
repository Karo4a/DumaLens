using DumaLens.Entities.Contracts;

namespace DumaLens.Entities;

/// <summary>
/// Личная коллекция исследователя: набор голосований и законопроектов
/// </summary>
/// <remarks>
/// Коллекция приватна и принадлежит владельцу (<see cref="OwnerId"/>); публикация и общий
/// доступ к коллекции не предусмотрены — только ссылка на поисковый запрос.
/// </remarks>
public class Collection : DbBaseEntity
{
    /// <summary>
    /// Владелец коллекции
    /// </summary>
    public Guid OwnerId { get; set; }

    /// <summary>
    /// Название коллекции
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Описание коллекции
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Владелец
    /// </summary>
    public User Owner { get; set; } = null!;
}