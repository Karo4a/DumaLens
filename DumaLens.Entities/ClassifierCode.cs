namespace DumaLens.Entities;

/// <summary>
/// Код классификатора правовых актов (Указ Президента РФ от 15.03.2000 № 511)
/// </summary>
/// <remarks>
/// Справочник официальных признаков СОЗД: код вида 180.020.040, родитель (следующий уровень
/// вверх по иерархии) и уровень вложенности. Названия сохраняются как в карточке;
/// код не выводится из текстовой метки.
/// </remarks>
public class ClassifierCode
{
    /// <summary>
    /// Код классификатора (например, 180.020.040)
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Код родительского раздела (null у верхнего уровня)
    /// </summary>
    public string? ParentCode { get; set; }

    /// <summary>
    /// Уровень вложенности (1 — раздел верхнего уровня)
    /// </summary>
    public int Level { get; set; }

    /// <summary>
    /// Название раздела
    /// </summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>
    /// Источник названия (документ классификатора или карточка СОЗД)
    /// </summary>
    public string Source { get; set; } = string.Empty;

    /// <summary>
    /// Версия классификатора или дата фиксации названия
    /// </summary>
    public string Version { get; set; } = string.Empty;
}