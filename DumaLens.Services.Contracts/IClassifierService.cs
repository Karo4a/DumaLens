using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Справочники официальных признаков (отрасли законодательства и тематические блоки)
/// </summary>
public interface IClassifierService
{
    /// <summary>
    /// Возвращает справочники для фильтров: разделы классификатора и тематические блоки
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    Task<ClassifierCatalogModel> GetCatalog(CancellationToken cancellationToken);
}