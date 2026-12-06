using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Экспертная важность законопроектов (Э12, 17-roles-design.md §6)
/// </summary>
public interface IBillImportanceService
{
    /// <summary>
    /// Возвращает экспертную оценку законопроекта (оценки может не быть — поля пустые)
    /// </summary>
    /// <exception cref="Exceptions.DumaLensNotFoundException">Законопроект не найден</exception>
    Task<ImportanceModel> Get(string billNumber, CancellationToken cancellationToken);

    /// <summary>
    /// Устанавливает или пересматривает экспертную оценку; прежнее значение попадает в аудит
    /// </summary>
    /// <exception cref="Exceptions.DumaLensNotFoundException">Законопроект не найден</exception>
    /// <exception cref="Exceptions.DumaLensValidationException">Оценка вне 0–10 или без обоснования</exception>
    Task<ImportanceModel> Set(string billNumber, SetImportanceModel model, CurrentUserModel user, CancellationToken cancellationToken);
}