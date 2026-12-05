namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Создание редакционного тега
/// </summary>
public class CreateTagModel
{
    /// <summary>
    /// Машинное имя тега
    /// </summary>
    public string Slug { get; set; } = string.Empty;

    /// <summary>
    /// Название тега
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Аспект разметки (instrument/subject/direction/assessment)
    /// </summary>
    public string Aspect { get; set; } = string.Empty;

    /// <summary>
    /// Определение тега
    /// </summary>
    public string? Description { get; set; }

    /// <summary>
    /// Экспериментальный тег (автоприменение правил запрещено)
    /// </summary>
    public bool IsExperimental { get; set; }
}