namespace DumaLens.Entities;

/// <summary>
/// Запись журнала аудита действий ролей
/// </summary>
/// <remarks>
/// Журнал — только добавление записей: строки не изменяются и не удаляются. Доступен
/// Администратору; Модератор видит свои действия в истории привязок и очереди
/// (17-roles-design.md, §8). Записи пишутся только в редакционный слой.
/// </remarks>
public class AuditEntry
{
    /// <summary>
    /// Идентификатор записи
    /// </summary>
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Идентификатор пользователя (null — системное действие, например CLI)
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Роль, в которой выполнено действие
    /// </summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// Код действия (tag.create, tag.approve, tag.reject, tag.merge, correction.apply, …)
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Тип объекта действия
    /// </summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор объекта действия в строковом виде (Guid, номер законопроекта, id сайта)
    /// </summary>
    public string EntityId { get; set; } = string.Empty;

    /// <summary>
    /// Снимок ключевых полей до действия (JSON)
    /// </summary>
    public string? BeforeJson { get; set; }

    /// <summary>
    /// Снимок ключевых полей после действия (JSON)
    /// </summary>
    public string? AfterJson { get; set; }

    /// <summary>
    /// Причина (обязательна для отклонения, объединения и исправлений)
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Время записи
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}