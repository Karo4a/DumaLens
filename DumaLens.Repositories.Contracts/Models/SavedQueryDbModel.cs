namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Проекция сохранённого поискового запроса
/// </summary>
public class SavedQueryDbModel
{
    /// <summary>
    /// Идентификатор запроса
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
    /// Каноническая строка запроса
    /// </summary>
    public string QueryString { get; set; } = string.Empty;

    /// <summary>
    /// Дата создания
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>
    /// Дата изменения
    /// </summary>
    public DateTimeOffset UpdatedAt { get; set; }
}