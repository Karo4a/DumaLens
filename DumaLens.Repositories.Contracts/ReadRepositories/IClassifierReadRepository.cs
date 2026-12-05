using DumaLens.Repositories.Contracts.Models;

namespace DumaLens.Repositories.Contracts.ReadRepositories;

/// <summary>
/// Репозиторий чтения справочника классификатора правовых актов
/// </summary>
public interface IClassifierReadRepository
{
    /// <summary>
    /// Возвращает все коды классификатора правовых актов (разделы, подразделы и третий уровень)
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Коды с уровнем и родителем, упорядоченные по коду</returns>
    Task<IReadOnlyCollection<ClassifierSectionDbModel>> GetAllSections(CancellationToken cancellationToken);
}