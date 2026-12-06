using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Entities.Contracts.Enums;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Repositories.Contracts.WriteRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Workspace;

/// <inheritdoc cref="ICollectionService"/>
public class CollectionService : ICollectionService, IServiceAnchor
{
    private readonly IValidateService validateService;
    private readonly ICollectionReadRepository collectionReadRepository;
    private readonly ICollectionWriteRepository collectionWriteRepository;
    private readonly ICollectionItemWriteRepository collectionItemWriteRepository;
    private readonly IVoteReadRepository voteReadRepository;
    private readonly IBillReadRepository billReadRepository;
    private readonly IUnitOfWork unitOfWork;

    /// <summary>
    /// Конструктор
    /// </summary>
    public CollectionService(
        IValidateService validateService,
        ICollectionReadRepository collectionReadRepository,
        ICollectionWriteRepository collectionWriteRepository,
        ICollectionItemWriteRepository collectionItemWriteRepository,
        IVoteReadRepository voteReadRepository,
        IBillReadRepository billReadRepository,
        IUnitOfWork unitOfWork)
    {
        this.validateService = validateService;
        this.collectionReadRepository = collectionReadRepository;
        this.collectionWriteRepository = collectionWriteRepository;
        this.collectionItemWriteRepository = collectionItemWriteRepository;
        this.voteReadRepository = voteReadRepository;
        this.billReadRepository = billReadRepository;
        this.unitOfWork = unitOfWork;
    }

    async Task<IReadOnlyCollection<CollectionModel>> ICollectionService.GetList(Guid ownerId, CancellationToken cancellationToken)
        => (await collectionReadRepository.GetByOwner(ownerId, cancellationToken)).Select(Map).ToList();

    async Task<CollectionModel> ICollectionService.Get(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var existing = await GetOwned(id, ownerId, cancellationToken);
        var items = await collectionReadRepository.GetItems(id, cancellationToken);
        var model = Map(existing);
        model.Items = await ResolveItems(items, cancellationToken);
        return model;
    }

    async Task<CollectionModel> ICollectionService.Create(CreateCollectionModel model, Guid ownerId, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var name = model.Name.Trim();
        var duplicate = await collectionReadRepository.GetByOwnerAndName(ownerId, name, cancellationToken);
        if (duplicate != null)
        {
            throw new DumaLensDuplicateException($"Коллекция с названием «{name}» уже существует");
        }

        var entity = new Collection
        {
            OwnerId = ownerId,
            Name = name,
            Description = NormalizeDescription(model.Description),
        };
        collectionWriteRepository.Add(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    async Task<CollectionModel> ICollectionService.Update(Guid id, UpdateCollectionModel model, Guid ownerId, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var existing = await GetOwned(id, ownerId, cancellationToken);
        var name = model.Name.Trim();
        var duplicate = await collectionReadRepository.GetByOwnerAndName(ownerId, name, cancellationToken);
        if (duplicate != null && duplicate.Id != id)
        {
            throw new DumaLensDuplicateException($"Коллекция с названием «{name}» уже существует");
        }

        var entity = new Collection
        {
            Id = existing.Id,
            OwnerId = existing.OwnerId,
            Name = name,
            Description = NormalizeDescription(model.Description),
            CreatedAt = existing.CreatedAt,
        };
        collectionWriteRepository.Edit(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    async Task ICollectionService.Delete(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var existing = await GetOwned(id, ownerId, cancellationToken);
        collectionWriteRepository.Delete(new Collection
        {
            Id = existing.Id,
            OwnerId = existing.OwnerId,
            Name = existing.Name,
            Description = existing.Description,
            CreatedAt = existing.CreatedAt,
            UpdatedAt = existing.UpdatedAt,
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    async Task<AddCollectionItemResultModel> ICollectionService.AddItem(Guid id, AddCollectionItemModel model, Guid ownerId, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var collection = await GetOwned(id, ownerId, cancellationToken);
        var itemType = CollectionTokens.Parse(model.ItemType)!.Value;
        var itemKey = await NormalizeAndValidateKey(itemType, model.ItemKey, cancellationToken);
        var items = await collectionReadRepository.GetItems(id, cancellationToken);
        var duplicate = items.FirstOrDefault(x => x.ItemType == itemType && x.ItemKey == itemKey);
        if (duplicate != null)
        {
            var resolved = await ResolveItems([duplicate], cancellationToken);
            return new AddCollectionItemResultModel { Item = resolved.Single(), Created = false };
        }

        var item = new CollectionItem
        {
            CollectionId = id,
            ItemType = itemType,
            ItemKey = itemKey,
        };
        collectionItemWriteRepository.Add(item);
        BumpCollection(collection);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var added = (await ResolveItems([new CollectionItemDbModel
        {
            CollectionId = id,
            ItemType = itemType,
            ItemKey = itemKey,
            CreatedAt = item.CreatedAt,
        }], cancellationToken)).Single();
        return new AddCollectionItemResultModel { Item = added, Created = true };
    }

    async Task ICollectionService.RemoveItem(Guid id, string itemType, string itemKey, Guid ownerId, CancellationToken cancellationToken)
    {
        var collection = await GetOwned(id, ownerId, cancellationToken);
        var parsedType = CollectionTokens.Parse(itemType)
            ?? throw new DumaLensValidationException([InvalidateItemModel.New(nameof(itemType), "Тип элемента должен быть vote или bill")]);
        var normalizedKey = itemKey.Trim();
        var items = await collectionReadRepository.GetItems(id, cancellationToken);
        var existing = items.FirstOrDefault(x => x.ItemType == parsedType && x.ItemKey == normalizedKey)
            ?? throw new DumaLensNotFoundException("Элемент коллекции не найден");
        collectionItemWriteRepository.Delete(new CollectionItem
        {
            CollectionId = existing.CollectionId,
            ItemType = existing.ItemType,
            ItemKey = existing.ItemKey,
        });
        BumpCollection(collection);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Находит коллекцию владельца; чужая коллекция неотличима от отсутствующей (404, без раскрытия)
    /// </summary>
    private async Task<CollectionDbModel> GetOwned(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var existing = await collectionReadRepository.GetById(id, cancellationToken);
        if (existing == null || existing.OwnerId != ownerId)
        {
            throw new DumaLensNotFoundException($"Коллекция {id} не найдена");
        }
        return existing;
    }

    /// <summary>
    /// Нормализует ключ элемента и проверяет существование объекта (голосование по id сайта, законопроект по номеру)
    /// </summary>
    private async Task<string> NormalizeAndValidateKey(CollectionItemType itemType, string itemKey, CancellationToken cancellationToken)
    {
        if (itemType == CollectionItemType.Vote)
        {
            var key = itemKey.Trim();
            if (!long.TryParse(key, out var siteId) || siteId <= 0)
            {
                throw new DumaLensValidationException([InvalidateItemModel.New(nameof(itemKey), "Идентификатор голосования должен быть положительным числом")]);
            }
            var votes = await voteReadRepository.GetSummariesBySiteIds([siteId], cancellationToken);
            if (votes.Count == 0)
            {
                throw new DumaLensNotFoundException($"Голосование {siteId} не найдено");
            }
            return siteId.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var number = itemKey.Trim();
        var bill = await billReadRepository.GetByNumber(number, cancellationToken);
        if (bill == null)
        {
            throw new DumaLensNotFoundException($"Законопроект «{number}» не найден");
        }
        return bill.Number;
    }

    /// <summary>
    /// Обновляет дату изменения коллекции при изменении состава элементов
    /// </summary>
    private void BumpCollection(CollectionDbModel collection)
        => collectionWriteRepository.Edit(new Collection
        {
            Id = collection.Id,
            OwnerId = collection.OwnerId,
            Name = collection.Name,
            Description = collection.Description,
            CreatedAt = collection.CreatedAt,
        });

    /// <summary>
    /// Дополняет элементы коллекции данными карточек: два пакетных запроса вместо N+1
    /// </summary>
    private async Task<IReadOnlyCollection<CollectionItemModel>> ResolveItems(IReadOnlyCollection<CollectionItemDbModel> items, CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return [];
        }
        var siteIds = items
            .Where(x => x.ItemType == CollectionItemType.Vote && long.TryParse(x.ItemKey, out _))
            .Select(x => long.Parse(x.ItemKey, System.Globalization.CultureInfo.InvariantCulture))
            .Distinct()
            .ToList();
        var billNumbers = items
            .Where(x => x.ItemType == CollectionItemType.Bill)
            .Select(x => x.ItemKey)
            .Distinct(StringComparer.Ordinal)
            .ToList();
        var votes = (await voteReadRepository.GetSummariesBySiteIds(siteIds, cancellationToken)).ToDictionary(x => x.SiteId);
        var bills = (await billReadRepository.GetSummariesByNumbers(billNumbers, cancellationToken))
            .ToDictionary(x => x.Number, StringComparer.Ordinal);
        return items.Select(item =>
        {
            if (item.ItemType == CollectionItemType.Vote)
            {
                var siteId = long.Parse(item.ItemKey, System.Globalization.CultureInfo.InvariantCulture);
                return votes.TryGetValue(siteId, out var vote)
                    ? new CollectionItemModel
                    {
                        ItemType = CollectionTokens.Vote,
                        ItemKey = item.ItemKey,
                        Title = vote.Title,
                        Href = $"/votes/{siteId}",
                        BillNumber = vote.BillNumber,
                        VotedAt = vote.VotedAt.ToOffset(TimeSpan.FromMinutes(vote.UtcOffsetMinutes)),
                        Stage = vote.Stage,
                        Outcome = vote.Outcome,
                        ExpertScore = vote.ExpertScore,
                    }
                    : new CollectionItemModel
                    {
                        ItemType = CollectionTokens.Vote,
                        ItemKey = item.ItemKey,
                        Title = $"Голосование № {siteId}",
                        Href = $"/votes/{siteId}",
                    };
            }

            return bills.TryGetValue(item.ItemKey, out var bill)
                ? new CollectionItemModel
                {
                    ItemType = CollectionTokens.Bill,
                    ItemKey = item.ItemKey,
                    Title = $"Законопроект № {item.ItemKey}",
                    Href = $"/bills/{Uri.EscapeDataString(item.ItemKey)}",
                    BillNumber = item.ItemKey,
                    ExpertScore = bill.ExpertScore,
                }
                : new CollectionItemModel
                {
                    ItemType = CollectionTokens.Bill,
                    ItemKey = item.ItemKey,
                    Title = $"Законопроект № {item.ItemKey}",
                    Href = $"/bills/{Uri.EscapeDataString(item.ItemKey)}",
                    BillNumber = item.ItemKey,
                };
        }).ToList();
    }

    private static string? NormalizeDescription(string? description)
        => string.IsNullOrWhiteSpace(description) ? null : description.Trim();

    private static CollectionModel Map(CollectionDbModel model)
        => new()
        {
            Id = model.Id,
            Name = model.Name,
            Description = model.Description,
            VoteCount = model.VoteCount,
            BillCount = model.BillCount,
            CreatedAt = model.CreatedAt,
            UpdatedAt = model.UpdatedAt,
        };

    private static CollectionModel Map(Collection entity)
        => new()
        {
            Id = entity.Id,
            Name = entity.Name,
            Description = entity.Description,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
        };
}