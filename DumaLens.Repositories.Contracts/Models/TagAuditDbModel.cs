namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Проекция записи журнала аудита
/// </summary>
public class TagAuditDbModel
{
    /// <summary>
    /// Идентификатор записи
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Идентификатор пользователя
    /// </summary>
    public Guid? UserId { get; set; }

    /// <summary>
    /// Имя пользователя (логин), если пользователь ещё существует
    /// </summary>
    public string? UserName { get; set; }

    /// <summary>
    /// Роль, в которой выполнено действие
    /// </summary>
    public string Role { get; set; } = string.Empty;

    /// <summary>
    /// Код действия
    /// </summary>
    public string Action { get; set; } = string.Empty;

    /// <summary>
    /// Тип объекта
    /// </summary>
    public string EntityType { get; set; } = string.Empty;

    /// <summary>
    /// Идентификатор объекта
    /// </summary>
    public string EntityId { get; set; } = string.Empty;

    /// <summary>
    /// Снимок до действия
    /// </summary>
    public string? BeforeJson { get; set; }

    /// <summary>
    /// Снимок после действия
    /// </summary>
    public string? AfterJson { get; set; }

    /// <summary>
    /// Причина действия
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Время записи
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}