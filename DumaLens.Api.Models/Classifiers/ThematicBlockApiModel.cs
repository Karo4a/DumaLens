namespace DumaLens.Api.Models.Classifiers;

/// <summary>
/// Тематический блок законопроектов
/// </summary>
public class ThematicBlockApiModel
{
    /// <summary>
    /// Идентификатор тематики из справочника API Госдумы
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Название тематического блока
    /// </summary>
    public string Name { get; set; } = string.Empty;
}