using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using Microsoft.EntityFrameworkCore;

namespace DumaLens.Repositories.ReadRepositories;

/// <inheritdoc cref="ISavedQueryReadRepository"/>
public class SavedQueryReadRepository : ISavedQueryReadRepository, IRepositoryAnchor
{
    private readonly IReader reader;

    /// <summary>
    /// Конструктор
    /// </summary>
    public SavedQueryReadRepository(IReader reader)
    {
        this.reader = reader;
    }

    Task<IReadOnlyCollection<SavedQueryDbModel>> ISavedQueryReadRepository.GetByOwner(Guid ownerId, CancellationToken cancellationToken)
        => reader.Read<SavedQuery>()
            .NotDeletedAt()
            .Where(x => x.OwnerId == ownerId)
            .OrderByDescending(x => x.UpdatedAt)
            .ThenBy(x => x.Name)
            .Select(x => Map(x))
            .ToReadOnlyCollectionAsync(cancellationToken);

    Task<SavedQueryDbModel?> ISavedQueryReadRepository.GetById(Guid id, CancellationToken cancellationToken)
        => reader.Read<SavedQuery>()
            .NotDeletedAt()
            .Where(x => x.Id == id)
            .Select(x => Map(x))
            .FirstOrDefaultAsync(cancellationToken);

    Task<SavedQueryDbModel?> ISavedQueryReadRepository.GetByOwnerAndName(Guid ownerId, string name, CancellationToken cancellationToken)
        => reader.Read<SavedQuery>()
            .NotDeletedAt()
            .Where(x => x.OwnerId == ownerId && x.Name == name)
            .Select(x => Map(x))
            .FirstOrDefaultAsync(cancellationToken);

    private static SavedQueryDbModel Map(SavedQuery x)
        => new()
        {
            Id = x.Id,
            OwnerId = x.OwnerId,
            Name = x.Name,
            QueryString = x.QueryString,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt,
        };
}