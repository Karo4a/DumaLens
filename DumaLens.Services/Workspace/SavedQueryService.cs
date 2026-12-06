using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Repositories.Contracts.WriteRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Workspace;

/// <inheritdoc cref="ISavedQueryService"/>
public class SavedQueryService : ISavedQueryService, IServiceAnchor
{
    private readonly IValidateService validateService;
    private readonly ISavedQueryReadRepository savedQueryReadRepository;
    private readonly ISavedQueryWriteRepository savedQueryWriteRepository;
    private readonly IUnitOfWork unitOfWork;

    /// <summary>
    /// Конструктор
    /// </summary>
    public SavedQueryService(
        IValidateService validateService,
        ISavedQueryReadRepository savedQueryReadRepository,
        ISavedQueryWriteRepository savedQueryWriteRepository,
        IUnitOfWork unitOfWork)
    {
        this.validateService = validateService;
        this.savedQueryReadRepository = savedQueryReadRepository;
        this.savedQueryWriteRepository = savedQueryWriteRepository;
        this.unitOfWork = unitOfWork;
    }

    async Task<IReadOnlyCollection<SavedQueryModel>> ISavedQueryService.GetList(Guid ownerId, CancellationToken cancellationToken)
        => (await savedQueryReadRepository.GetByOwner(ownerId, cancellationToken)).Select(Map).ToList();

    async Task<SavedQueryModel> ISavedQueryService.Create(CreateSavedQueryModel model, Guid ownerId, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var name = model.Name.Trim();
        var existing = await savedQueryReadRepository.GetByOwnerAndName(ownerId, name, cancellationToken);
        if (existing != null)
        {
            throw new DumaLensDuplicateException($"Запрос с названием «{name}» уже сохранён");
        }

        var entity = new SavedQuery
        {
            OwnerId = ownerId,
            Name = name,
            QueryString = model.QueryString.Trim(),
        };
        savedQueryWriteRepository.Add(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    async Task<SavedQueryModel> ISavedQueryService.Update(Guid id, UpdateSavedQueryModel model, Guid ownerId, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var existing = await GetOwned(id, ownerId, cancellationToken);
        var name = model.Name.Trim();
        var duplicate = await savedQueryReadRepository.GetByOwnerAndName(ownerId, name, cancellationToken);
        if (duplicate != null && duplicate.Id != id)
        {
            throw new DumaLensDuplicateException($"Запрос с названием «{name}» уже сохранён");
        }

        var entity = new SavedQuery
        {
            Id = existing.Id,
            OwnerId = existing.OwnerId,
            Name = name,
            QueryString = model.QueryString.Trim(),
            CreatedAt = existing.CreatedAt,
        };
        savedQueryWriteRepository.Edit(entity);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    async Task ISavedQueryService.Delete(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var existing = await GetOwned(id, ownerId, cancellationToken);
        savedQueryWriteRepository.Delete(new SavedQuery
        {
            Id = existing.Id,
            OwnerId = existing.OwnerId,
            Name = existing.Name,
            QueryString = existing.QueryString,
            CreatedAt = existing.CreatedAt,
            UpdatedAt = existing.UpdatedAt,
        });
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Находит запрос владельца; чужой запрос неотличим от отсутствующего (404, без раскрытия)
    /// </summary>
    private async Task<SavedQueryDbModel> GetOwned(Guid id, Guid ownerId, CancellationToken cancellationToken)
    {
        var existing = await savedQueryReadRepository.GetById(id, cancellationToken);
        if (existing == null || existing.OwnerId != ownerId)
        {
            throw new DumaLensNotFoundException($"Запрос {id} не найден");
        }
        return existing;
    }

    private static SavedQueryModel Map(SavedQueryDbModel model)
        => new()
        {
            Id = model.Id,
            Name = model.Name,
            QueryString = model.QueryString,
            CreatedAt = model.CreatedAt,
            UpdatedAt = model.UpdatedAt,
        };

    private static SavedQueryModel Map(SavedQuery entity)
        => new()
        {
            Id = entity.Id,
            Name = entity.Name,
            QueryString = entity.QueryString,
            CreatedAt = entity.CreatedAt,
            UpdatedAt = entity.UpdatedAt,
        };
}