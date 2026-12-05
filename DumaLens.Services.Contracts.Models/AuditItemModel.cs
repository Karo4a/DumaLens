namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Запись журнала аудита
/// </summary>
public class AuditItemModel
{
    /// <summary>
    /// Идентификатор записи
    /// </summary>
    public Guid Id { get; set; }

    /// <summary>
    /// Логин пользователя
    /// </summary>
    public string? UserName { get; set; }

    /// <summary>
    /// Роль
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
    /// Человекочитаемая подпись объекта (номер законопроекта, тег, голосование)
    /// </summary>
    public string? EntityLabel { get; set; }

    /// <summary>
    /// Ссылка на объект в интерфейсе (null — ссылки нет)
    /// </summary>
    public string? EntityHref { get; set; }

    /// <summary>
    /// Снимок до действия
    /// </summary>
    public string? BeforeJson { get; set; }

    /// <summary>
    /// Снимок после действия
    /// </summary>
    public string? AfterJson { get; set; }

    /// <summary>
    /// Причина
    /// </summary>
    public string? Reason { get; set; }

    /// <summary>
    /// Время записи
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}