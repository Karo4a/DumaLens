namespace DumaLens.Entities.Contracts.Enums;

/// <summary>
/// Статус тега в справочнике
/// </summary>
/// <remarks>
/// Тег публикуется, если он <see cref="Active"/> и у него есть хотя бы одна привязка
/// <see cref="TagBindingStatus.Approved"/>; привязки к <see cref="Merged"/> и <see cref="Archived"/>
/// тегам остаются в истории, но в публичную часть не попадают (17-roles-design.md, §5.2).
/// </remarks>
public enum TagStatus
{
    /// <summary>
    /// Действует
    /// </summary>
    Active = 0,
    /// <summary>
    /// Объединён с другим тегом
    /// </summary>
    Merged = 1,
    /// <summary>
    /// Выведен из оборота
    /// </summary>
    Archived = 2
}