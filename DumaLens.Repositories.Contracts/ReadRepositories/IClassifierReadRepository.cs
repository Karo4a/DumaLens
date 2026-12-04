using DumaLens.Repositories.Contracts.Models;

namespace DumaLens.Repositories.Contracts.ReadRepositories;

/// <summary>
/// Репозиторий чтения справочника классификатора правовых актов
/// </summary>
public interface IClassifierReadRepository
{
    /// <summary>
    /// Возвращает разделы верхнего уровня классификатора правовых актов (код и название)
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    /// <returns>Разделы, упорядоченные по коду</returns>
    Task<IReadOnlyCollection<ClassifierSectionDbModel>> GetTopLevelSections(CancellationToken cancellationToken);
}