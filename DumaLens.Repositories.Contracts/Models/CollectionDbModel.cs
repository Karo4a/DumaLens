namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Проекция личной коллекции со счётчиками элементов
/// </summary>
public class CollectionDbModel
{
    /// <summary>
    /// Идентификатор коллекции
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Владелец
    /// </summary>
    public Guid OwnerId { get; set; }

    /// <summary>
    /// Название
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Описание
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Число голосований в коллекции
    /// </summary>
    public int VoteCount { get; set; }

    /// <summary>
    /// Число законопроектов в коллекции
    /// </summary>
    public int BillCount { get; set; }

    /// <summary>
    /// Дата создания
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Дата изменения
    /// </summary>
    public DateTimeOffset UpdatedAt { get; set; }
}