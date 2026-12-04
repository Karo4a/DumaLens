namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Справочники официальных признаков для фильтров интерфейса
/// </summary>
public class ClassifierCatalogModel
{
    /// <summary>
    /// Разделы отрасли законодательства (двадцать верхних разделов классификатора)
    /// </summary>
    public IReadOnlyCollection<ClassifierSectionModel> LegalBranches { get; set; } = [];

    /// <summary>
    /// Тематические блоки (шесть значений справочника API Госдумы)
    /// </summary>
    public IReadOnlyCollection<ThematicBlockModel> ThematicBlocks { get; set; } = [];
}