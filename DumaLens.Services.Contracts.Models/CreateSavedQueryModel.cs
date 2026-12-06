namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Создание сохранённого поискового запроса
/// </summary>
public class CreateSavedQueryModel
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