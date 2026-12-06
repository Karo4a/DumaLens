namespace DumaLens.Importer.Sozd;

/// <summary>
/// Итоги импорта официальных признаков СОЗД
/// </summary>
public sealed class SozdSummary
{
    /// <summary>
    /// Число просмотренных законопроектов (после фильтра --resume)
    /// </summary>
    public int Processed { get; set; }

    /// <summary>
    /// Число импортированных карточек
    /// </summary>
    public int Imported { get; set; }

    /// <summary>
    /// Число пропущенных законопроектов (--resume)
    /// </summary>
    public int Skipped { get; set; }

    /// <summary>
    /// Число карточек, недоступных или не разобранных (сайт не ответил, ошибка записи)
    /// </summary>
    public int Failed { get; set; }

    /// <summary>
    /// Число сохранённых строк отрасли законодательства
    /// </summary>
    public int Branches { get; set; }

    /// <summary>
    /// Число строк отрасли, которым код раздела определён по названию (в карточке его не было)
    /// </summary>
    public int ResolvedBranches { get; set; }

    /// <summary>
    /// Число сохранённых тематических блоков
    /// </summary>
    public int ThematicBlocks { get; set; }

    /// <summary>
    /// Число сохранённых наборов официальных атрибутов
    /// </summary>
    public int AttributeSets { get; set; }

    /// <summary>
    /// Длительность импорта
    /// </summary>
    public TimeSpan Elapsed { get; set; }
}