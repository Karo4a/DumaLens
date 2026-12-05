namespace DumaLens.Entities.Contracts.Enums;

/// <summary>
/// Статус исправления нормализации
/// </summary>
/// <remarks>
/// Исправления не удаляются физически: откат — новая запись со статусом
/// <see cref="Reverted"/>, а не удаление строки (17-roles-design.md, §8).
/// </remarks>
public enum CorrectionStatus
{
    /// <summary>
    /// Применено
    /// </summary>
    Applied = 0,
    /// <summary>
    /// Откачено
    /// </summary>
    Reverted = 1
}