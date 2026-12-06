namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Изменение сохранённого поискового запроса
/// </summary>
public class UpdateSavedQueryModel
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