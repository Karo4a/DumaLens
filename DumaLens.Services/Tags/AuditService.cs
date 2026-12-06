using AutoMapper;
using DumaLens.Common.Contracts;
using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Repositories.Contracts.WriteRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Tags;

/// <inheritdoc cref="IAuditService"/>
public class AuditService : IAuditService, IServiceAnchor
{
    private readonly IAuditEntryWriteRepository auditEntryWriteRepository;
    private readonly ITagReadRepository tagReadRepository;
    private readonly IDateTimeProvider dateTimeProvider;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public AuditService(
        IAuditEntryWriteRepository auditEntryWriteRepository,
        ITagReadRepository tagReadRepository,
        IDateTimeProvider dateTimeProvider,
        IMapper mapper)
    {
        this.auditEntryWriteRepository = auditEntryWriteRepository;
        this.tagReadRepository = tagReadRepository;
        this.dateTimeProvider = dateTimeProvider;
        this.mapper = mapper;
    }

    async Task<AuditPageModel> IAuditService.GetPage(AuditQueryModel query, CancellationToken cancellationToken)
    {
        if (query.From is { } from && query.To is { } to && from > to)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(query.From), "Начало периода позже его конца")]);
        }

        var page = Math.Max(query.Page, TagValidationConstants.PageMin);
        var pageSize = Math.Clamp(query.PageSize, TagValidationConstants.PageSizeMin, TagValidationConstants.PageSizeMax);
        var (items, totalCount) = await tagReadRepository.GetAuditPage(
            page,
            pageSize,
            query.EntityType,
            query.Action,
            query.From,
            query.To,
            cancellationToken);
        var models = mapper.Map<IReadOnlyCollection<AuditItemModel>>(items);
        await EnrichAsync(models, cancellationToken);
        return new AuditPageModel
        {
            TotalCount = totalCount,
            Items = models,
        };
    }

    /// <summary>
    /// Дополняет записи аудита человекочитаемыми подписями и ссылками на объекты
    /// </summary>
    private async Task EnrichAsync(IReadOnlyCollection<AuditItemModel> items, CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return;
        }

        var billIds = new HashSet<Guid>();
        var voteIds = new HashSet<Guid>();
        var tagIds = new HashSet<Guid>();
        foreach (var item in items)
        {
            var parts = SplitEntityId(item.EntityId);
            switch (item.EntityType)
            {
                case TagValidationConstants.EntityBillTag when parts.Length == 2:
                    if (Guid.TryParse(parts[0], out var billId))
                    {
                        billIds.Add(billId);
                    }
                    if (Guid.TryParse(parts[1], out var billTagId))
                    {
                        tagIds.Add(billTagId);
                    }
                    break;
                case TagValidationConstants.EntityVoteTag when parts.Length == 2:
                    if (Guid.TryParse(parts[0], out var voteId))
                    {
                        voteIds.Add(voteId);
                    }
                    if (Guid.TryParse(parts[1], out var voteTagId))
                    {
                        tagIds.Add(voteTagId);
                    }
                    break;
                case TagValidationConstants.EntityTag when Guid.TryParse(item.EntityId, out var tagId):
                    tagIds.Add(tagId);
                    break;
                case ImportanceValidationConstants.EntityBillImportance when Guid.TryParse(item.EntityId, out var importanceBillId):
                    billIds.Add(importanceBillId);
                    break;
            }
        }

        var billNumbers = await tagReadRepository.GetBillNumbers(billIds.ToList(), cancellationToken);
        var tagTitles = await tagReadRepository.GetTagTitles(tagIds.ToList(), cancellationToken);
        var voteSiteIds = await tagReadRepository.GetVoteSiteIds(voteIds.ToList(), cancellationToken);

        foreach (var item in items)
        {
            var parts = SplitEntityId(item.EntityId);
            switch (item.EntityType)
            {
                case TagValidationConstants.EntityBillTag when parts.Length == 2:
                    billNumbers.TryGetValue(ParseGuid(parts[0]), out var billNumber);
                    tagTitles.TryGetValue(ParseGuid(parts[1]), out var billTagTitle);
                    item.EntityLabel = billNumber == null
                        ? "Привязка к законопроекту"
                        : billTagTitle == null ? $"№ {billNumber}" : $"№ {billNumber} · {billTagTitle}";
                    item.EntityHref = billNumber == null ? null : $"/bills/{Uri.EscapeDataString(billNumber)}";
                    break;
                case TagValidationConstants.EntityVoteTag when parts.Length == 2:
                    voteSiteIds.TryGetValue(ParseGuid(parts[0]), out var voteSiteId);
                    tagTitles.TryGetValue(ParseGuid(parts[1]), out var voteTagTitle);
                    item.EntityLabel = voteSiteId == 0
                        ? "Привязка к голосованию"
                        : voteTagTitle == null ? $"Голосование № {voteSiteId}" : $"Голосование № {voteSiteId} · {voteTagTitle}";
                    item.EntityHref = voteSiteId == 0 ? null : $"/votes/{voteSiteId}";
                    break;
                case TagValidationConstants.EntityTag when Guid.TryParse(item.EntityId, out var tagId):
                    tagTitles.TryGetValue(tagId, out var tagTitle);
                    item.EntityLabel = tagTitle == null ? "Тег" : $"Тег «{tagTitle}»";
                    item.EntityHref = "/tags";
                    break;
                case ImportanceValidationConstants.EntityBillImportance when Guid.TryParse(item.EntityId, out var importanceBillId):
                    billNumbers.TryGetValue(importanceBillId, out var importanceBillNumber);
                    item.EntityLabel = importanceBillNumber == null
                        ? "Экспертная важность законопроекта"
                        : $"Экспертная важность № {importanceBillNumber}";
                    item.EntityHref = importanceBillNumber == null ? null : $"/bills/{Uri.EscapeDataString(importanceBillNumber)}";
                    break;
                case TagValidationConstants.EntityRule:
                    item.EntityLabel = item.EntityId == "all" ? "Все правила" : $"Правило {Short(item.EntityId)}";
                    break;
                case TagValidationConstants.EntityVote when long.TryParse(item.EntityId, out var correctionSiteId):
                    item.EntityLabel = $"Голосование № {correctionSiteId}";
                    item.EntityHref = $"/votes/{correctionSiteId}";
                    break;
                default:
                    item.EntityLabel = $"{item.EntityType} {item.EntityId}";
                    break;
            }
        }
    }

    private static string[] SplitEntityId(string value)
        => value.Split(':', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    private static Guid ParseGuid(string value)
        => Guid.TryParse(value, out var id) ? id : Guid.Empty;

    private static string Short(string value)
        => value.Length <= 8 ? value : value[..8] + "…";

    Task IAuditService.Record(CurrentUserModel? user, string action, string entityType, string entityId, string? beforeJson, string? afterJson, string? reason, CancellationToken cancellationToken)
    {
        auditEntryWriteRepository.Add(new AuditEntry
        {
            UserId = user?.UserId,
            Role = user?.Role ?? "System",
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            BeforeJson = AuditSnapshot.Truncate(beforeJson),
            AfterJson = AuditSnapshot.Truncate(afterJson),
            Reason = reason,
            CreatedAt = dateTimeProvider.UtcNow(),
        });
        return Task.CompletedTask;
    }
}