using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Журнал аудита действий ролей
/// </summary>
public interface IAuditService
{
    /// <summary>
    /// Возвращает страницу журнала (доступна Администратору)
    /// </summary>
    Task<AuditPageModel> GetPage(AuditQueryModel query, CancellationToken cancellationToken);

    /// <summary>
    /// Добавляет запись аудита в единицу работы вызывающего кода (фиксация — его SaveChangesAsync)
    /// </summary>
    /// <param name="user">Автор действия (null — системное действие CLI)</param>
    /// <param name="action">Код действия (tag.create, tag.approve, correction.apply, …)</param>
    /// <param name="entityType">Тип объекта</param>
    /// <param name="entityId">Идентификатор объекта</param>
    /// <param name="beforeJson">Снимок до действия (JSON)</param>
    /// <param name="afterJson">Снимок после действия (JSON)</param>
    /// <param name="reason">Причина действия</param>
    /// <param name="cancellationToken">Токен отмены</param>
    Task Record(CurrentUserModel? user, string action, string entityType, string entityId, string? beforeJson, string? afterJson, string? reason, CancellationToken cancellationToken);
}