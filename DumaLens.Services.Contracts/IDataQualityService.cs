using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Качество данных редакционного слоя: карантин, стадия, номер законопроекта, заголовок
/// </summary>
public interface IDataQualityService
{
    /// <summary>
    /// Возвращает экран качества: карантин, голосования без стадии и историю исправлений
    /// </summary>
    Task<QualityPageModel> GetPage(CancellationToken cancellationToken);

    /// <summary>
    /// Применяет исправление нормализации с записью в аудит
    /// </summary>
    Task Apply(ApplyCorrectionModel model, CurrentUserModel user, CancellationToken cancellationToken);

    /// <summary>
    /// Откатывает исправление: возвращает прежнее значение и пишет новую запись статуса reverted
    /// </summary>
    Task Revert(Guid id, string reason, CurrentUserModel user, CancellationToken cancellationToken);
}