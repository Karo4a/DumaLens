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

    Task<IReadOnlyCollection<ClassifierSectionDbModel>> IClassifierReadRepository.GetAllSections(CancellationToken cancellationToken)
        => reader.Read<ClassifierCode>()
            .OrderBy(x => x.Code)
            .Select(x => new ClassifierSectionDbModel
            {
                Code = x.Code,
                Title = x.Name,
                Level = x.Level,
                ParentCode = x.ParentCode,
            })
            .ToReadOnlyCollectionAsync(cancellationToken);
}