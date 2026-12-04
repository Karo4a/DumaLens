namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Тематический блок для фильтра поиска
/// </summary>
public class ThematicBlockModel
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