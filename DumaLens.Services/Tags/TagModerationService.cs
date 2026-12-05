using AutoMapper;
using DumaLens.Common.Contracts;
using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Entities.Contracts.Enums;
using DumaLens.Entities.ValidationConstants;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Repositories.Contracts.WriteRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Tags;

/// <inheritdoc cref="ITagModerationService"/>
public class TagModerationService : ITagModerationService, IServiceAnchor
{
    private const string BillEntityType = "bill";
    private const string VoteEntityType = "vote";

    private readonly IValidateService validateService;
    private readonly ITagReadRepository tagReadRepository;
    private readonly ITagWriteRepository tagWriteRepository;
    private readonly IBillTagWriteRepository billTagWriteRepository;
    private readonly IVoteTagWriteRepository voteTagWriteRepository;
    private readonly ITagRuleWriteRepository tagRuleWriteRepository;
    private readonly IBillReadRepository billReadRepository;
    private readonly IAuditService auditService;
    private readonly IUnitOfWork unitOfWork;
    private readonly IDateTimeProvider dateTimeProvider;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public TagModerationService(
        IValidateService validateService,
        ITagReadRepository tagReadRepository,
        ITagWriteRepository tagWriteRepository,
        IBillTagWriteRepository billTagWriteRepository,
        IVoteTagWriteRepository voteTagWriteRepository,
        ITagRuleWriteRepository tagRuleWriteRepository,
        IBillReadRepository billReadRepository,
        IAuditService auditService,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IMapper mapper)
    {
        this.validateService = validateService;
        this.tagReadRepository = tagReadRepository;
        this.tagWriteRepository = tagWriteRepository;
        this.billTagWriteRepository = billTagWriteRepository;
        this.voteTagWriteRepository = voteTagWriteRepository;
        this.tagRuleWriteRepository = tagRuleWriteRepository;
        this.billReadRepository = billReadRepository;
        this.auditService = auditService;
        this.unitOfWork = unitOfWork;
        this.dateTimeProvider = dateTimeProvider;
        this.mapper = mapper;
    }

    async Task<TagModerationPageModel> ITagModerationService.GetCatalog(TagQueueQueryModel query, CancellationToken cancellationToken)
    {
        await validateService.Validate(query, cancellationToken);
        var catalog = await tagReadRepository.GetCatalog(cancellationToken);
        var page = Math.Max(query.Page, TagValidationConstants.PageMin);
        var pageSize = Math.Clamp(query.PageSize, TagValidationConstants.PageSizeMin, TagValidationConstants.PageSizeMax);
        var (queue, totalCount) = await tagReadRepository.GetPendingQueue(new TagQueueQueryDbModel
        {
            Page = page,
            PageSize = pageSize,
            TagId = query.TagId,
            Source = TagTokens.ParseBindingSource(query.Source),
            EntityType = query.EntityType,
            MinConfidence = query.MinConfidence,
        }, cancellationToken);
        return new TagModerationPageModel
        {
            Tags = mapper.Map<IReadOnlyCollection<TagModel>>(catalog),
            Queue = mapper.Map<IReadOnlyCollection<TagQueueItemModel>>(queue),
            QueueTotalCount = totalCount,
        };
    }

    async Task<TagModel> ITagModerationService.Create(CreateTagModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var slug = model.Slug.Trim().ToLowerInvariant();
        var existing = await tagReadRepository.GetBySlug(slug, cancellationToken);
        if (existing != null)
        {
            throw new DumaLensDuplicateException($"Тег с машинным именем «{slug}» уже существует");
        }

        var aspect = Enum.Parse<TagAspect>(model.Aspect, ignoreCase: true);
        var tag = new Tag
        {
            Slug = slug,
            Title = model.Title.Trim(),
            Aspect = aspect,
            Sentiment = null,
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            Status = TagStatus.Active,
            MergedIntoTagId = null,
            IsExperimental = model.IsExperimental,
        };
        tagWriteRepository.Add(tag);
        await auditService.Record(user, TagValidationConstants.AuditTagCreate, TagValidationConstants.EntityTag, tag.Id.ToString(), null, AuditSnapshot.ToJson(Snapshot(tag)), null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MapTag(tag);
    }

    async Task<TagModel> ITagModerationService.Update(Guid id, UpdateTagModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var existing = await tagReadRepository.GetById(id, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Тег {id} не найден");
        if (existing.Status != TagStatus.Active)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(Tag.Status), "Изменять можно только действующий тег: объединённый или архивный — история")]);
        }

        var before = AuditSnapshot.ToJson(Snapshot(existing));
        var tag = ToEntity(existing);
        tag.Title = model.Title.Trim();
        tag.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        tagWriteRepository.Edit(tag);
        await auditService.Record(user, TagValidationConstants.AuditTagUpdate, TagValidationConstants.EntityTag, id.ToString(), before, AuditSnapshot.ToJson(Snapshot(tag)), null, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MapTag(tag);
    }

    async Task<TagModel> ITagModerationService.Merge(Guid id, TagMergeModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        if (id == model.TargetId)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(model.TargetId), "Нельзя объединить тег с самим собой")]);
        }

        var source = await tagReadRepository.GetById(id, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Тег {id} не найден");
        var target = await tagReadRepository.GetById(model.TargetId, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Целевой тег {model.TargetId} не найден");
        if (source.Status != TagStatus.Active)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(Tag.Status), "Объединять можно только действующий тег")]);
        }

        if (target.Status != TagStatus.Active)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(model.TargetId), "Целевой тег должен быть действующим")]);
        }

        var before = AuditSnapshot.ToJson(Snapshot(source));
        var targetBillBindings = (await tagReadRepository.GetBillBindings(target.Id, cancellationToken)).ToDictionary(x => x.BillId);
        var sourceBillBindings = await tagReadRepository.GetBillBindings(source.Id, cancellationToken);
        var copied = 0;
        var upgraded = 0;
        foreach (var binding in sourceBillBindings)
        {
            // Дубликаты схлопываются по ключу: строка не создаётся, но подтверждение источника
            // переносится — approved при merge не понижается до pending цели
            if (!targetBillBindings.TryGetValue(binding.BillId, out var existing))
            {
                billTagWriteRepository.Add(CloneBinding(binding, target.Id));
                copied++;
            }
            else if (StatusRank(binding.Status) > StatusRank(existing.Status))
            {
                CopyBindingState(existing, binding);
                billTagWriteRepository.Edit(existing);
                upgraded++;
            }
        }

        var targetVoteBindings = (await tagReadRepository.GetVoteBindings(target.Id, cancellationToken)).ToDictionary(x => x.VoteId);
        var sourceVoteBindings = await tagReadRepository.GetVoteBindings(source.Id, cancellationToken);
        foreach (var binding in sourceVoteBindings)
        {
            if (!targetVoteBindings.TryGetValue(binding.VoteId, out var existing))
            {
                voteTagWriteRepository.Add(CloneBinding(binding, target.Id));
                copied++;
            }
            else if (StatusRank(binding.Status) > StatusRank(existing.Status))
            {
                existing.Status = binding.Status;
                existing.Source = binding.Source;
                existing.AssignedBy = binding.AssignedBy;
                existing.Justification = binding.Justification;
                existing.MethodVersion = binding.MethodVersion;
                existing.ReviewedBy = binding.ReviewedBy;
                existing.ReviewedAt = binding.ReviewedAt;
                voteTagWriteRepository.Edit(existing);
                upgraded++;
            }
        }

        var merged = ToEntity(source);
        merged.Status = TagStatus.Merged;
        merged.MergedIntoTagId = target.Id;
        tagWriteRepository.Edit(merged);
        var after = AuditSnapshot.ToJson(new
        {
            Status = TagTokens.Status(merged.Status),
            MergedIntoTagId = merged.MergedIntoTagId,
            CopiedBindings = copied,
            UpgradedBindings = upgraded,
        });
        await auditService.Record(user, TagValidationConstants.AuditTagMerge, TagValidationConstants.EntityTag, id.ToString(), before, after, model.Reason.Trim(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MapTag(merged);
    }

    async Task<TagModel> ITagModerationService.Archive(Guid id, TagArchiveModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var existing = await tagReadRepository.GetById(id, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Тег {id} не найден");
        if (existing.Status == TagStatus.Merged)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(Tag.Status), "Объединённый тег нельзя архивировать: он остаётся историей слияния")]);
        }

        if (existing.Status == TagStatus.Archived)
        {
            // Повторная архивация — no-op без новой записи аудита
            return MapTag(existing);
        }

        var before = AuditSnapshot.ToJson(Snapshot(existing));
        var tag = ToEntity(existing);
        tag.Status = TagStatus.Archived;
        tagWriteRepository.Edit(tag);
        await auditService.Record(user, TagValidationConstants.AuditTagArchive, TagValidationConstants.EntityTag, id.ToString(), before, AuditSnapshot.ToJson(new { Status = TagTokens.Status(tag.Status) }), model.Reason.Trim(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MapTag(tag);
    }

    async Task<TagModel> ITagModerationService.Restore(Guid id, TagRestoreModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var existing = await tagReadRepository.GetById(id, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Тег {id} не найден");
        if (existing.Status == TagStatus.Merged)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(Tag.Status), "Объединённый тег не восстанавливается: привязки уже перенесены на целевой тег")]);
        }

        if (existing.Status == TagStatus.Active)
        {
            return MapTag(existing);
        }

        var before = AuditSnapshot.ToJson(Snapshot(existing));
        var tag = ToEntity(existing);
        tag.Status = TagStatus.Active;
        tagWriteRepository.Edit(tag);
        await auditService.Record(user, TagValidationConstants.AuditTagRestore, TagValidationConstants.EntityTag, id.ToString(), before, AuditSnapshot.ToJson(new { Status = TagTokens.Status(tag.Status) }), model.Reason.Trim(), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return MapTag(tag);
    }

    async Task ITagModerationService.ApproveBinding(TagBindingDecisionModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var tag = await GetActiveTag(model.TagId, cancellationToken);
        var now = dateTimeProvider.UtcNow();
        switch (model.EntityType)
        {
            case BillEntityType:
                {
                    var binding = await tagReadRepository.GetBillBinding(model.EntityId, tag.Id, cancellationToken)
                        ?? throw new DumaLensNotFoundException("Привязка тега к законопроекту не найдена");
                    if (binding.Status == TagBindingStatus.Approved)
                    {
                        return;
                    }

                    var before = AuditSnapshot.ToJson(new { Status = binding.Status.ToString(), binding.Justification });
                    binding.Status = TagBindingStatus.Approved;
                    binding.ReviewedBy = user.UserId;
                    binding.ReviewedAt = now;
                    binding.UpdatedAt = now;
                    billTagWriteRepository.Edit(binding);
                    await auditService.Record(user, TagValidationConstants.AuditTagApprove, TagValidationConstants.EntityBillTag, $"{model.EntityId}:{tag.Id}", before, AuditSnapshot.ToJson(new { Status = binding.Status.ToString(), ReviewedBy = user.UserId }), null, cancellationToken);
                    break;
                }
            case VoteEntityType:
                {
                    var binding = await tagReadRepository.GetVoteBinding(model.EntityId, tag.Id, cancellationToken)
                        ?? throw new DumaLensNotFoundException("Привязка тега к голосованию не найдена");
                    if (binding.Status == TagBindingStatus.Approved)
                    {
                        return;
                    }

                    var before = AuditSnapshot.ToJson(new { Status = binding.Status.ToString(), binding.Justification });
                    binding.Status = TagBindingStatus.Approved;
                    binding.ReviewedBy = user.UserId;
                    binding.ReviewedAt = now;
                    binding.UpdatedAt = now;
                    voteTagWriteRepository.Edit(binding);
                    await auditService.Record(user, TagValidationConstants.AuditTagApprove, TagValidationConstants.EntityVoteTag, $"{model.EntityId}:{tag.Id}", before, AuditSnapshot.ToJson(new { Status = binding.Status.ToString(), ReviewedBy = user.UserId }), null, cancellationToken);
                    break;
                }
            default:
                throw new DumaLensValidationException([InvalidateItemModel.New(nameof(model.EntityType), "Тип объекта должен быть bill или vote")]);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    async Task ITagModerationService.RejectBinding(TagBindingDecisionModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        if (string.IsNullOrWhiteSpace(model.Reason))
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(model.Reason), "Причина отклонения обязательна")]);
        }

        var tag = await GetActiveTag(model.TagId, cancellationToken);
        var now = dateTimeProvider.UtcNow();
        var reason = model.Reason.Trim();
        switch (model.EntityType)
        {
            case BillEntityType:
                {
                    var binding = await tagReadRepository.GetBillBinding(model.EntityId, tag.Id, cancellationToken)
                        ?? throw new DumaLensNotFoundException("Привязка тега к законопроекту не найдена");
                    if (binding.Status == TagBindingStatus.Rejected)
                    {
                        return;
                    }

                    var before = AuditSnapshot.ToJson(new { Status = binding.Status.ToString(), binding.Justification });
                    binding.Status = TagBindingStatus.Rejected;
                    binding.ReviewedBy = user.UserId;
                    binding.ReviewedAt = now;
                    binding.UpdatedAt = now;
                    billTagWriteRepository.Edit(binding);
                    await auditService.Record(user, TagValidationConstants.AuditTagReject, TagValidationConstants.EntityBillTag, $"{model.EntityId}:{tag.Id}", before, AuditSnapshot.ToJson(new { Status = binding.Status.ToString(), ReviewedBy = user.UserId }), reason, cancellationToken);
                    break;
                }
            case VoteEntityType:
                {
                    var binding = await tagReadRepository.GetVoteBinding(model.EntityId, tag.Id, cancellationToken)
                        ?? throw new DumaLensNotFoundException("Привязка тега к голосованию не найдена");
                    if (binding.Status == TagBindingStatus.Rejected)
                    {
                        return;
                    }

                    var before = AuditSnapshot.ToJson(new { Status = binding.Status.ToString(), binding.Justification });
                    binding.Status = TagBindingStatus.Rejected;
                    binding.ReviewedBy = user.UserId;
                    binding.ReviewedAt = now;
                    binding.UpdatedAt = now;
                    voteTagWriteRepository.Edit(binding);
                    await auditService.Record(user, TagValidationConstants.AuditTagReject, TagValidationConstants.EntityVoteTag, $"{model.EntityId}:{tag.Id}", before, AuditSnapshot.ToJson(new { Status = binding.Status.ToString(), ReviewedBy = user.UserId }), reason, cancellationToken);
                    break;
                }
            default:
                throw new DumaLensValidationException([InvalidateItemModel.New(nameof(model.EntityType), "Тип объекта должен быть bill или vote")]);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    async Task ITagModerationService.AttachToBill(string billNumber, ManualTagModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var bill = await billReadRepository.GetByNumber(billNumber.Trim(), cancellationToken)
            ?? throw new DumaLensNotFoundException($"Законопроект «{billNumber}» не найден");
        var tag = await GetActiveTagBySlug(model.Slug, cancellationToken);
        var now = dateTimeProvider.UtcNow();
        var binding = await tagReadRepository.GetBillBinding(bill.Id, tag.Id, cancellationToken);
        var justification = string.IsNullOrWhiteSpace(model.Justification) ? null : model.Justification.Trim();
        if (binding == null)
        {
            binding = new BillTag
            {
                BillId = bill.Id,
                TagId = tag.Id,
                Status = TagBindingStatus.Approved,
                Source = TagBindingSource.Manual,
                AssignedBy = user.UserId,
                Justification = justification,
                MethodVersion = TagValidationConstants.MethodVersion,
                ReviewedBy = user.UserId,
                ReviewedAt = now,
                CreatedAt = now,
                UpdatedAt = now,
            };
            billTagWriteRepository.Add(binding);
        }
        else
        {
            // Повторная ручная привязка снимает отклонение и возвращает approved с новым обоснованием
            binding.Status = TagBindingStatus.Approved;
            binding.Source = TagBindingSource.Manual;
            binding.AssignedBy = user.UserId;
            binding.Justification = justification;
            binding.MethodVersion = TagValidationConstants.MethodVersion;
            binding.ReviewedBy = user.UserId;
            binding.ReviewedAt = now;
            binding.UpdatedAt = now;
            billTagWriteRepository.Edit(binding);
        }

        await auditService.Record(user, TagValidationConstants.AuditTagAttach, TagValidationConstants.EntityBillTag, $"{bill.Id}:{tag.Id}", null, AuditSnapshot.ToJson(new { Bill = bill.Number, Tag = tag.Slug, Status = binding.Status.ToString() }), justification, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    async Task ITagModerationService.AttachToVote(long siteId, ManualTagModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var vote = await tagReadRepository.GetVoteForCorrection(siteId, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Голосование {siteId} не найдено");
        if (vote.BillId.HasValue)
        {
            // Инвариант модели: VoteTag — только для голосований без законопроекта, остальные наследуют теги
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(siteId), "У голосования есть законопроект: тег ставится на законопроект, голосование наследует его теги")]);
        }

        var tag = await GetActiveTagBySlug(model.Slug, cancellationToken);
        var now = dateTimeProvider.UtcNow();
        var binding = await tagReadRepository.GetVoteBinding(vote.Id, tag.Id, cancellationToken);
        var justification = string.IsNullOrWhiteSpace(model.Justification) ? null : model.Justification.Trim();
        if (binding == null)
        {
            binding = new VoteTag
            {
                VoteId = vote.Id,
                TagId = tag.Id,
                Status = TagBindingStatus.Approved,
                Source = TagBindingSource.Manual,
                AssignedBy = user.UserId,
                Justification = justification,
                MethodVersion = TagValidationConstants.MethodVersion,
                ReviewedBy = user.UserId,
                ReviewedAt = now,
                CreatedAt = now,
                UpdatedAt = now,
            };
            voteTagWriteRepository.Add(binding);
        }
        else
        {
            binding.Status = TagBindingStatus.Approved;
            binding.Source = TagBindingSource.Manual;
            binding.AssignedBy = user.UserId;
            binding.Justification = justification;
            binding.MethodVersion = TagValidationConstants.MethodVersion;
            binding.ReviewedBy = user.UserId;
            binding.ReviewedAt = now;
            binding.UpdatedAt = now;
            voteTagWriteRepository.Edit(binding);
        }

        await auditService.Record(user, TagValidationConstants.AuditTagAttach, TagValidationConstants.EntityVoteTag, $"{vote.Id}:{tag.Id}", null, AuditSnapshot.ToJson(new { Vote = vote.SiteId, Tag = tag.Slug, Status = binding.Status.ToString() }), justification, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<TagDbModel> GetActiveTag(Guid id, CancellationToken cancellationToken)
    {
        var tag = await tagReadRepository.GetById(id, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Тег {id} не найден");
        if (tag.Status != TagStatus.Active)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(Tag.Status), "Привязки принимаются только для действующего тега")]);
        }

        return tag;
    }

    private async Task<TagDbModel> GetActiveTagBySlug(string slug, CancellationToken cancellationToken)
    {
        var tag = await tagReadRepository.GetBySlug(slug.Trim().ToLowerInvariant(), cancellationToken)
            ?? throw new DumaLensNotFoundException($"Тег «{slug}» не найден");
        if (tag.Status != TagStatus.Active)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(Tag.Status), "Привязки принимаются только для действующего тега")]);
        }

        return tag;
    }

    /// <summary>
    /// Старшинство статуса привязки при объединении: approved перекрывает pending, pending — rejected
    /// </summary>
    private static int StatusRank(TagBindingStatus status)
        => status switch
        {
            TagBindingStatus.Approved => 2,
            TagBindingStatus.Pending => 1,
            _ => 0,
        };

    /// <summary>
    /// Переносит состояние привязки источника на привязку цели (дубликат по ключу)
    /// </summary>
    private static void CopyBindingState(BillTag target, BillTag source)
    {
        target.Status = source.Status;
        target.Source = source.Source;
        target.AssignedBy = source.AssignedBy;
        target.Justification = source.Justification;
        target.MethodVersion = source.MethodVersion;
        target.ReviewedBy = source.ReviewedBy;
        target.ReviewedAt = source.ReviewedAt;
        target.Confidence = source.Confidence;
        target.EvidenceCount = source.EvidenceCount;
    }

    private static Tag ToEntity(TagDbModel model)
        => new()
        {
            Id = model.Id,
            Slug = model.Slug,
            Title = model.Title,
            Aspect = model.Aspect,
            Sentiment = model.Sentiment,
            Description = model.Description,
            Status = model.Status,
            MergedIntoTagId = model.MergedIntoTagId,
            IsExperimental = model.IsExperimental,
            CreatedAt = model.CreatedAt,
            UpdatedAt = model.UpdatedAt,
        };

    private static BillTag CloneBinding(BillTag binding, Guid targetTagId)
        => new()
        {
            BillId = binding.BillId,
            TagId = targetTagId,
            Status = binding.Status,
            Source = binding.Source,
            AssignedBy = binding.AssignedBy,
            Justification = binding.Justification,
            MethodVersion = binding.MethodVersion,
            ReviewedBy = binding.ReviewedBy,
            ReviewedAt = binding.ReviewedAt,
            Confidence = binding.Confidence,
            EvidenceCount = binding.EvidenceCount,
            CreatedAt = binding.CreatedAt,
            UpdatedAt = binding.UpdatedAt,
        };

    private static VoteTag CloneBinding(VoteTag binding, Guid targetTagId)
        => new()
        {
            VoteId = binding.VoteId,
            TagId = targetTagId,
            Status = binding.Status,
            Source = binding.Source,
            AssignedBy = binding.AssignedBy,
            Justification = binding.Justification,
            MethodVersion = binding.MethodVersion,
            ReviewedBy = binding.ReviewedBy,
            ReviewedAt = binding.ReviewedAt,
            CreatedAt = binding.CreatedAt,
            UpdatedAt = binding.UpdatedAt,
        };

    private TagModel MapTag(Tag tag)
        => MapModel(new TagDbModel
        {
            Id = tag.Id,
            Slug = tag.Slug,
            Title = tag.Title,
            Aspect = tag.Aspect,
            Sentiment = tag.Sentiment,
            Description = tag.Description,
            Status = tag.Status,
            MergedIntoTagId = tag.MergedIntoTagId,
            IsExperimental = tag.IsExperimental,
            CreatedAt = tag.CreatedAt,
            UpdatedAt = tag.UpdatedAt,
        });

    private TagModel MapTag(TagDbModel tag) => MapModel(tag);

    private TagModel MapModel(TagDbModel tag)
        => new()
        {
            Id = tag.Id,
            Slug = tag.Slug,
            Title = tag.Title,
            Aspect = TagTokens.Aspect(tag.Aspect),
            Sentiment = tag.Sentiment,
            Description = tag.Description,
            Status = TagTokens.Status(tag.Status),
            MergedIntoTagId = tag.MergedIntoTagId,
            IsExperimental = tag.IsExperimental,
        };

    private static object Snapshot(TagDbModel tag)
        => new
        {
            tag.Slug,
            tag.Title,
            Aspect = TagTokens.Aspect(tag.Aspect),
            tag.Description,
            Status = TagTokens.Status(tag.Status),
            tag.MergedIntoTagId,
            tag.IsExperimental,
        };

    private static object Snapshot(Tag tag)
        => new
        {
            tag.Slug,
            tag.Title,
            Aspect = TagTokens.Aspect(tag.Aspect),
            tag.Description,
            Status = TagTokens.Status(tag.Status),
            tag.MergedIntoTagId,
            tag.IsExperimental,
        };
}