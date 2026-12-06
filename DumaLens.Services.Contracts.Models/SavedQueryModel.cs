namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Сохранённый поисковый запрос
/// </summary>
public class SavedQueryModel
{
    /// <summary>
    /// Идентификатор запроса
    /// </summary>
    public Guid Id { get; set; }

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