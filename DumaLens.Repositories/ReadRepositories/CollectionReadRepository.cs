using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Entities.Contracts.Enums;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using Microsoft.EntityFrameworkCore;

namespace DumaLens.Repositories.ReadRepositories;

/// <inheritdoc cref="ICollectionReadRepository"/>
public class CollectionReadRepository : ICollectionReadRepository, IRepositoryAnchor
{
    private readonly IReader reader;

    /// <summary>
    /// Конструктор
    /// </summary>
    public CollectionReadRepository(IReader reader)
    {
        this.reader = reader;
    }

    Task<IReadOnlyCollection<CollectionDbModel>> ICollectionReadRepository.GetByOwner(Guid ownerId, CancellationToken cancellationToken)
        => reader.Read<Collection>()
            .NotDeletedAt()
            .Where(x => x.OwnerId == ownerId)
            .OrderByDescending(x => x.UpdatedAt)
            .ThenBy(x => x.Name)
            .Select(x => new CollectionDbModel
            {
                Id = x.Id,
                OwnerId = x.OwnerId,
                Name = x.Name,
                Description = x.Description,
                VoteCount = reader.Read<CollectionItem>().Count(i => i.CollectionId == x.Id && i.ItemType == CollectionItemType.Vote),
                BillCount = reader.Read<CollectionItem>().Count(i => i.CollectionId == x.Id && i.ItemType == CollectionItemType.Bill),
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .ToReadOnlyCollectionAsync(cancellationToken);

    Task<CollectionDbModel?> ICollectionReadRepository.GetById(Guid id, CancellationToken cancellationToken)
        => reader.Read<Collection>()
            .NotDeletedAt()
            .Where(x => x.Id == id)
            .Select(x => new CollectionDbModel
            {
                Id = x.Id,
                OwnerId = x.OwnerId,
                Name = x.Name,
                Description = x.Description,
                VoteCount = reader.Read<CollectionItem>().Count(i => i.CollectionId == x.Id && i.ItemType == CollectionItemType.Vote),
                BillCount = reader.Read<CollectionItem>().Count(i => i.CollectionId == x.Id && i.ItemType == CollectionItemType.Bill),
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);

    Task<CollectionDbModel?> ICollectionReadRepository.GetByOwnerAndName(Guid ownerId, string name, CancellationToken cancellationToken)
        => reader.Read<Collection>()
            .NotDeletedAt()
            .Where(x => x.OwnerId == ownerId && x.Name == name)
            .Select(x => new CollectionDbModel
            {
                Id = x.Id,
                OwnerId = x.OwnerId,
                Name = x.Name,
                Description = x.Description,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);

    Task<IReadOnlyCollection<CollectionItemDbModel>> ICollectionReadRepository.GetItems(Guid collectionId, CancellationToken cancellationToken)
        => reader.Read<CollectionItem>()
            .Where(x => x.CollectionId == collectionId)
            .OrderBy(x => x.ItemType)
            .ThenBy(x => x.ItemKey)
            .Select(x => new CollectionItemDbModel
            {
                CollectionId = x.CollectionId,
                ItemType = x.ItemType,
                ItemKey = x.ItemKey,
                CreatedAt = x.CreatedAt,
            })
            .ToReadOnlyCollectionAsync(cancellationToken);
}