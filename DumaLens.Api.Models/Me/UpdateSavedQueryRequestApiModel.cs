namespace DumaLens.Api.Models.Me;

/// <summary>
/// Изменение сохранённого поискового запроса
/// </summary>
public class UpdateSavedQueryRequestApiModel
{
    /// <summary>
    /// Название
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Каноническая строка запроса
    /// </summary>
    public string QueryString { get; set; } = string.Empty;
}