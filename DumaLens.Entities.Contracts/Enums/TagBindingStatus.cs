namespace DumaLens.Entities.Contracts.Enums;

/// <summary>
/// Статус привязки тега к голосованию или законопроекту
/// </summary>
/// <remarks>
/// Очередь модерации — это срез привязок <see cref="Pending"/>, отдельного словаря у неё нет.
/// </remarks>
public enum TagBindingStatus
{
    /// <summary>
    /// Создана автоправилом, ждёт проверки Модератором
    /// </summary>
    Pending = 0,
    /// <summary>
    /// Проверена Модератором, участвует в фильтрах и карточках
    /// </summary>
    Approved = 1,
    /// <summary>
    /// Отклонена с причиной, хранится для истории
    /// </summary>
    Rejected = 2
}