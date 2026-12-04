namespace DumaLens.Api.Models.Classifiers;

/// <summary>
/// Справочники официальных признаков для фильтров интерфейса
/// </summary>
public class ClassifierCatalogApiModel
{
    /// <summary>
    /// Разделы отрасли законодательства (двадцать верхних разделов классификатора)
    /// </summary>
    public IReadOnlyCollection<ClassifierSectionApiModel> LegalBranches { get; set; } = [];

    /// <summary>
    /// Тематические блоки (шесть значений справочника API Госдумы)
    /// </summary>
    public IReadOnlyCollection<ThematicBlockApiModel> ThematicBlocks { get; set; } = [];
}