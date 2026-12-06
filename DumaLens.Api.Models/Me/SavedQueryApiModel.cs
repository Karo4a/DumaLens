namespace DumaLens.Api.Models.Me;

/// <summary>
/// Сохранённый поисковый запрос
/// </summary>
public class SavedQueryApiModel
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