using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using Microsoft.EntityFrameworkCore;

namespace DumaLens.Repositories.ReadRepositories;

/// <inheritdoc cref="IClassifierReadRepository"/>
public class ClassifierReadRepository : IClassifierReadRepository, IRepositoryAnchor
{
    private readonly IReader reader;

    /// <summary>
    /// Конструктор
    /// </summary>
    public ClassifierReadRepository(IReader reader)
    {
        this.reader = reader;
    }

    Task<IReadOnlyCollection<ClassifierSectionDbModel>> IClassifierReadRepository.GetTopLevelSections(CancellationToken cancellationToken)
        => reader.Read<ClassifierCode>()
            .Where(x => x.Level == 1)
            .OrderBy(x => x.Code)
            .Select(x => new ClassifierSectionDbModel
            {
                Code = x.Code,
                Title = x.Name,
            })
            .ToReadOnlyCollectionAsync(cancellationToken);
}