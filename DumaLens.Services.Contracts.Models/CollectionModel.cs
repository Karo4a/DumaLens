namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Личная коллекция исследователя
/// </summary>
public class CollectionModel
{
    /// <summary>
    /// Идентификатор коллекции
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Название
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Описание
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Число голосований
    /// </summary>
    public int VoteCount { get; set; }

    /// <summary>
    /// Число законопроектов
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

    /// <summary>
    /// Элементы коллекции (в списке коллекций не заполняются)
    /// </summary>
    public IReadOnlyCollection<CollectionItemModel> Items { get; set; } = [];
}