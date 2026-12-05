namespace DumaLens.Entities.Contracts.Enums;

/// <summary>
/// Источник привязки тега
/// </summary>
public enum TagBindingSource
{
    /// <summary>
    /// Ручная разметка Модератора
    /// </summary>
    Manual = 0,
    /// <summary>
    /// Сработавшее автоправило (regex по нормализованному заголовку)
    /// </summary>
    AutoKeyword = 1
}