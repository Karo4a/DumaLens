namespace DumaLens.Entities.Contracts.Enums;

/// <summary>
/// Аспект редакционного тега
/// </summary>
/// <remarks>
/// Аспект <see cref="Assessment"/> зарезервирован: в Э11 тегов с ним нет — оценка требует
/// методики, обязательного обоснования и второго ревьюера (18-initial-tags.md, §5.2).
/// </remarks>
public enum TagAspect
{
    /// <summary>
    /// Инструмент политики — что законопроект делает
    /// </summary>
    Instrument = 0,
    /// <summary>
    /// Предметная область — чего касается
    /// </summary>
    Subject = 1,
    /// <summary>
    /// Направление изменения — в какую сторону
    /// </summary>
    Direction = 2,
    /// <summary>
    /// Оценка (зарезервирован, в Э11 не используется)
    /// </summary>
    Assessment = 3
}