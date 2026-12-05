using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Entities.Contracts.Enums;
using DumaLens.Entities.ValidationConstants;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using Microsoft.EntityFrameworkCore;

namespace DumaLens.Repositories.ReadRepositories;

/// <inheritdoc cref="ITagReadRepository"/>
public class TagReadRepository : ITagReadRepository, IRepositoryAnchor
{
    private readonly IReader reader;

    /// <summary>
    /// Конструктор
    /// </summary>
    public TagReadRepository(IReader reader)
    {
        this.reader = reader;
    }

    async Task<IReadOnlyCollection<TagPublicDbModel>> ITagReadRepository.GetPublicTags(CancellationToken cancellationToken)
    {
        var tags = await reader.Read<Tag>()
            .NotDeletedAt()
            .Where(x => x.Status == TagStatus.Active)
            .Select(x => new TagDbModel
            {
                Id = x.Id,
                Slug = x.Slug,
                Title = x.Title,
                Aspect = x.Aspect,
                Sentiment = x.Sentiment,
                Description = x.Description,
                Status = x.Status,
                MergedIntoTagId = x.MergedIntoTagId,
                IsExperimental = x.IsExperimental,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .ToListAsync(cancellationToken);
        if (tags.Count == 0)
        {
            return [];
        }

        var approvedBillTags = reader.Read<BillTag>().Where(x => x.Status == TagBindingStatus.Approved);
        var approvedVoteTags = reader.Read<VoteTag>().Where(x => x.Status == TagBindingStatus.Approved);
        var billCounts = await approvedBillTags
            .GroupBy(x => x.TagId)
            .Select(group => new { TagId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);
        var directVoteCounts = await approvedVoteTags
            .GroupBy(x => x.TagId)
            .Select(group => new { TagId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);
        // Наследование: голосование учитывается в теге законопроекта (approved-привязка BillTags)
        var inheritedVoteCounts = await (from vote in reader.Read<Vote>().NotDeletedAt()
                                         join binding in approvedBillTags on vote.BillId equals (Guid?)binding.BillId
                                         group vote by binding.TagId into grouped
                                         select new
                                         {
                                             TagId = grouped.Key,
                                             Count = grouped.Select(x => x.Id).Distinct().Count(),
                                         })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);

        return tags
            .Select(tag =>
            {
                var billCount = billCounts.TryGetValue(tag.Id, out var bills) ? bills : 0;
                var voteCount = (directVoteCounts.TryGetValue(tag.Id, out var direct) ? direct : 0)
                    + (inheritedVoteCounts.TryGetValue(tag.Id, out var inherited) ? inherited : 0);
                return new TagPublicDbModel
                {
                    Id = tag.Id,
                    Slug = tag.Slug,
                    Title = tag.Title,
                    Aspect = tag.Aspect,
                    Description = tag.Description,
                    IsExperimental = tag.IsExperimental,
                    BillCount = billCount,
                    VoteCount = voteCount,
                };
            })
            .Where(x => x.BillCount + x.VoteCount > 0)
            .OrderBy(x => x.Aspect)
            .ThenBy(x => x.Title)
            .ToList();
    }

    async Task<IReadOnlyCollection<TagCatalogDbModel>> ITagReadRepository.GetCatalog(CancellationToken cancellationToken)
    {
        var tags = await reader.Read<Tag>()
            .NotDeletedAt()
            .Select(x => new TagDbModel
            {
                Id = x.Id,
                Slug = x.Slug,
                Title = x.Title,
                Aspect = x.Aspect,
                Sentiment = x.Sentiment,
                Description = x.Description,
                Status = x.Status,
                MergedIntoTagId = x.MergedIntoTagId,
                IsExperimental = x.IsExperimental,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .ToListAsync(cancellationToken);
        var approvedBillTags = reader.Read<BillTag>().Where(x => x.Status == TagBindingStatus.Approved);
        var billCounts = await approvedBillTags
            .GroupBy(x => x.TagId)
            .Select(group => new { TagId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);
        var directVoteCounts = await reader.Read<VoteTag>()
            .Where(x => x.Status == TagBindingStatus.Approved)
            .GroupBy(x => x.TagId)
            .Select(group => new { TagId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);
        var inheritedVoteCounts = await (from vote in reader.Read<Vote>().NotDeletedAt()
                                         join binding in approvedBillTags on vote.BillId equals (Guid?)binding.BillId
                                         group vote by binding.TagId into grouped
                                         select new
                                         {
                                             TagId = grouped.Key,
                                             Count = grouped.Select(x => x.Id).Distinct().Count(),
                                         })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);
        var pendingBillCounts = await reader.Read<BillTag>()
            .Where(x => x.Status == TagBindingStatus.Pending)
            .GroupBy(x => x.TagId)
            .Select(group => new { TagId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);
        var pendingVoteCounts = await reader.Read<VoteTag>()
            .Where(x => x.Status == TagBindingStatus.Pending)
            .GroupBy(x => x.TagId)
            .Select(group => new { TagId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(x => x.TagId, x => x.Count, cancellationToken);

        return tags
            .Select(tag => new TagCatalogDbModel
            {
                Id = tag.Id,
                Slug = tag.Slug,
                Title = tag.Title,
                Aspect = tag.Aspect,
                Description = tag.Description,
                Status = tag.Status,
                MergedIntoTagId = tag.MergedIntoTagId,
                IsExperimental = tag.IsExperimental,
                BillCount = billCounts.TryGetValue(tag.Id, out var bills) ? bills : 0,
                VoteCount = (directVoteCounts.TryGetValue(tag.Id, out var direct) ? direct : 0)
                    + (inheritedVoteCounts.TryGetValue(tag.Id, out var inherited) ? inherited : 0),
                // Pending-привязки неактивного тега согласовать нельзя (Approve даёт 422) — счётчик только для active
                PendingCount = tag.Status == TagStatus.Active
                                    ? (pendingBillCounts.TryGetValue(tag.Id, out var pendingBills) ? pendingBills : 0)
                                        + (pendingVoteCounts.TryGetValue(tag.Id, out var pendingVotes) ? pendingVotes : 0)
                                    : 0,
            })
            .OrderBy(x => x.Aspect)
            .ThenBy(x => x.Status)
            .ThenBy(x => x.Title)
            .ToList();
    }

    Task<TagDbModel?> ITagReadRepository.GetById(Guid id, CancellationToken cancellationToken)
        => ProjectTags(reader.Read<Tag>().NotDeletedAt().Where(x => x.Id == id))
            .FirstOrDefaultAsync(cancellationToken);

    Task<TagDbModel?> ITagReadRepository.GetBySlug(string slug, CancellationToken cancellationToken)
        => ProjectTags(reader.Read<Tag>().NotDeletedAt().Where(x => x.Slug == slug))
            .FirstOrDefaultAsync(cancellationToken);

    async Task<IReadOnlyCollection<TagDbModel>> ITagReadRepository.GetByIds(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await ProjectTags(reader.Read<Tag>().NotDeletedAt().Where(x => ids.Contains(x.Id)))
            .ToListAsync(cancellationToken);
    }

    async Task<IReadOnlyCollection<TagDbModel>> ITagReadRepository.GetApprovedTagsForBill(Guid billId, CancellationToken cancellationToken)
        => await ProjectTags(from binding in reader.Read<BillTag>()
                             join tag in reader.Read<Tag>().NotDeletedAt() on binding.TagId equals tag.Id
                             where binding.BillId == billId
                                   && binding.Status == TagBindingStatus.Approved
                                   && tag.Status == TagStatus.Active
                             orderby tag.Aspect, tag.Title
                             select tag)
            .ToListAsync(cancellationToken);

    async Task<IReadOnlyCollection<TagDbModel>> ITagReadRepository.GetApprovedTagsForVote(Guid voteId, CancellationToken cancellationToken)
    {
        var billId = await reader.Read<Vote>()
            .NotDeletedAt()
            .Where(x => x.Id == voteId)
            .Select(x => x.BillId)
            .FirstOrDefaultAsync(cancellationToken);
        var ownTags = await ProjectTags(from binding in reader.Read<VoteTag>()
                                        join tag in reader.Read<Tag>().NotDeletedAt() on binding.TagId equals tag.Id
                                        where binding.VoteId == voteId
                                              && binding.Status == TagBindingStatus.Approved
                                              && tag.Status == TagStatus.Active
                                        select tag)
            .ToListAsync(cancellationToken);
        var inheritedTags = billId is { } id
            ? await ProjectTags(from binding in reader.Read<BillTag>()
                                join tag in reader.Read<Tag>().NotDeletedAt() on binding.TagId equals tag.Id
                                where binding.BillId == id
                                      && binding.Status == TagBindingStatus.Approved
                                      && tag.Status == TagStatus.Active
                                select tag)
                .ToListAsync(cancellationToken)
            : [];
        return ownTags
            .Concat(inheritedTags)
            .GroupBy(x => x.Id)
            .Select(group => group.First())
            .OrderBy(x => x.Aspect)
            .ThenBy(x => x.Title)
            .ToList();
    }

    async Task<IReadOnlyDictionary<Guid, IReadOnlyCollection<TagDbModel>>> ITagReadRepository.GetApprovedTagsForVotes(IReadOnlyCollection<Guid> voteIds, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, IReadOnlyCollection<TagDbModel>>(voteIds.Count);
        if (voteIds.Count == 0)
        {
            return result;
        }

        var votes = await reader.Read<Vote>()
            .NotDeletedAt()
            .Where(x => voteIds.Contains(x.Id))
            .Select(x => new { x.Id, x.BillId })
            .ToListAsync(cancellationToken);
        if (votes.Count == 0)
        {
            return result;
        }

        var ownRows = await (from binding in reader.Read<VoteTag>()
                             where voteIds.Contains(binding.VoteId) && binding.Status == TagBindingStatus.Approved
                             select new { binding.VoteId, binding.TagId })
            .ToListAsync(cancellationToken);
        var ownLinks = ownRows
            .Select(x => new TagLink { OwnerId = x.VoteId, TagId = x.TagId })
            .ToList();
        var billIds = votes.Where(x => x.BillId.HasValue).Select(x => x.BillId!.Value).Distinct().ToList();
        var inheritedLinks = new List<TagLink>();
        if (billIds.Count > 0)
        {
            var rows = await (from binding in reader.Read<BillTag>()
                              where billIds.Contains(binding.BillId) && binding.Status == TagBindingStatus.Approved
                              select new { binding.BillId, binding.TagId })
                .ToListAsync(cancellationToken);
            inheritedLinks = rows
                .Select(x => new TagLink { OwnerId = x.BillId, TagId = x.TagId })
                .ToList();
        }
        var tagIds = ownLinks.Select(x => x.TagId)
            .Concat(inheritedLinks.Select(x => x.TagId))
            .Distinct()
            .ToList();
        // Публичная выдача видит только действующие теги: привязки merged/archived остаются историей
        var tags = tagIds.Count == 0
            ? new List<TagDbModel>()
            : (await ((ITagReadRepository)this).GetByIds(tagIds, cancellationToken))
                .Where(x => x.Status == TagStatus.Active)
                .ToList();
        var tagIndex = tags.ToDictionary(x => x.Id);
        var ownByVote = ownLinks
            .GroupBy(x => x.OwnerId)
            .ToDictionary(group => group.Key, group => group.Select(x => x.TagId).ToList());
        var inheritedByBill = inheritedLinks
            .GroupBy(x => x.OwnerId)
            .ToDictionary(group => group.Key, group => group.Select(x => x.TagId).ToList());

        foreach (var vote in votes)
        {
            var ids = new HashSet<Guid>();
            if (ownByVote.TryGetValue(vote.Id, out var own))
            {
                ids.UnionWith(own);
            }
            if (vote.BillId is { } billId && inheritedByBill.TryGetValue(billId, out var inherited))
            {
                ids.UnionWith(inherited);
            }
            result[vote.Id] = ids
                .Where(tagIndex.ContainsKey)
                .Select(id => tagIndex[id])
                .OrderBy(x => x.Aspect)
                .ThenBy(x => x.Title, StringComparer.Ordinal)
                .ToList();
        }
        return result;
    }

    /// <summary>
    /// Связь объекта привязки с тегом для пакетной загрузки тегов выдачи
    /// </summary>
    private sealed class TagLink
    {
        /// <summary>
        /// Идентификатор голосования или законопроекта
        /// </summary>
        public Guid OwnerId { get; set; }

        /// <summary>
        /// Идентификатор тега
        /// </summary>
        public Guid TagId { get; set; }
    }

    async Task<(IReadOnlyCollection<TagQueueItemDbModel> Items, int TotalCount)> ITagReadRepository.GetPendingQueue(TagQueueQueryDbModel query, CancellationToken cancellationToken)
    {
        var page = Math.Max(query.Page, TagValidationConstants.PageMin);
        var pageSize = Math.Clamp(query.PageSize, TagValidationConstants.PageSizeMin, TagValidationConstants.PageSizeMax);
        var skip = (page - 1) * pageSize;
        var take = skip + pageSize;
        var source = query.Source;
        var includeBills = string.IsNullOrWhiteSpace(query.EntityType)
            || string.Equals(query.EntityType, "bill", StringComparison.OrdinalIgnoreCase);
        var includeVotes = string.IsNullOrWhiteSpace(query.EntityType)
            || string.Equals(query.EntityType, "vote", StringComparison.OrdinalIgnoreCase);

        // Очередь — только по действующим тегам: привязку merged/archived тега согласовать нельзя.
        // Фильтры применяются до подсчёта и до выборки страницы.
        var billQuery =
            from binding in reader.Read<BillTag>()
            join bill in reader.Read<Bill>().NotDeletedAt() on binding.BillId equals bill.Id
            join tag in reader.Read<Tag>().NotDeletedAt() on binding.TagId equals tag.Id
            where binding.Status == TagBindingStatus.Pending && tag.Status == TagStatus.Active
            select new TagQueueItemDbModel
            {
                EntityId = bill.Id,
                EntityType = "bill",
                EntityKey = bill.Number,
                EntityTitle = bill.Number,
                TagId = tag.Id,
                TagSlug = tag.Slug,
                TagTitle = tag.Title,
                Source = binding.Source,
                Justification = binding.Justification,
                Confidence = binding.Confidence,
                EvidenceCount = binding.EvidenceCount,
                CreatedAt = binding.CreatedAt,
            };
        if (query.TagId is { } tagId)
        {
            billQuery = billQuery.Where(x => x.TagId == tagId);
        }
        if (query.MinConfidence is { } minConfidence)
        {
            billQuery = billQuery.Where(x => x.Confidence == null || x.Confidence >= minConfidence);
        }
        if (source is { } billSource)
        {
            billQuery = billQuery.Where(x => x.Source == billSource);
        }

        var voteQuery =
            from binding in reader.Read<VoteTag>()
            join vote in reader.Read<Vote>().NotDeletedAt() on binding.VoteId equals vote.Id
            join tag in reader.Read<Tag>().NotDeletedAt() on binding.TagId equals tag.Id
            where binding.Status == TagBindingStatus.Pending && tag.Status == TagStatus.Active
            select new TagQueueItemDbModel
            {
                EntityId = vote.Id,
                EntityType = "vote",
                EntityKey = vote.SiteId.ToString(),
                EntityTitle = vote.Title,
                TagId = tag.Id,
                TagSlug = tag.Slug,
                TagTitle = tag.Title,
                Source = binding.Source,
                Justification = binding.Justification,
                Confidence = null,
                EvidenceCount = 0,
                CreatedAt = binding.CreatedAt,
            };
        if (query.TagId is { } voteTagId)
        {
            voteQuery = voteQuery.Where(x => x.TagId == voteTagId);
        }
        if (source is { } voteSource)
        {
            voteQuery = voteQuery.Where(x => x.Source == voteSource);
        }

        var billTotal = includeBills ? await billQuery.CountAsync(cancellationToken) : 0;
        var voteTotal = includeVotes ? await voteQuery.CountAsync(cancellationToken) : 0;
        var billRows = includeBills
            ? await billQuery
                .OrderByDescending(x => x.Confidence ?? 0m)
                .ThenBy(x => x.CreatedAt)
                .Take(take)
                .ToListAsync(cancellationToken)
            : new List<TagQueueItemDbModel>();
        var voteRows = includeVotes
            ? await voteQuery
                .OrderByDescending(x => x.Confidence ?? 0m)
                .ThenBy(x => x.CreatedAt)
                .Take(take)
                .ToListAsync(cancellationToken)
            : new List<TagQueueItemDbModel>();

        // Объединение двух отсортированных источников: первые skip+pageSize каждой стороны
        // содержат всю страницу объединения, поэтому выборка каждого источника ограничена take.
        var items = billRows
            .Concat(voteRows)
            .OrderByDescending(x => x.Confidence ?? 0m)
            .ThenBy(x => x.CreatedAt)
            .ThenBy(x => x.EntityTitle, StringComparer.Ordinal)
            .Skip(skip)
            .Take(pageSize)
            .ToList();
        return (items, billTotal + voteTotal);
    }

    Task<BillTag?> ITagReadRepository.GetBillBinding(Guid billId, Guid tagId, CancellationToken cancellationToken)
        => reader.Read<BillTag>()
            .Where(x => x.BillId == billId && x.TagId == tagId)
            .Select(x => new BillTag
            {
                BillId = x.BillId,
                TagId = x.TagId,
                Status = x.Status,
                Source = x.Source,
                AssignedBy = x.AssignedBy,
                Justification = x.Justification,
                Confidence = x.Confidence,
                EvidenceCount = x.EvidenceCount,
                MethodVersion = x.MethodVersion,
                ReviewedBy = x.ReviewedBy,
                ReviewedAt = x.ReviewedAt,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);

    Task<VoteTag?> ITagReadRepository.GetVoteBinding(Guid voteId, Guid tagId, CancellationToken cancellationToken)
        => reader.Read<VoteTag>()
            .Where(x => x.VoteId == voteId && x.TagId == tagId)
            .Select(x => new VoteTag
            {
                VoteId = x.VoteId,
                TagId = x.TagId,
                Status = x.Status,
                Source = x.Source,
                AssignedBy = x.AssignedBy,
                Justification = x.Justification,
                MethodVersion = x.MethodVersion,
                ReviewedBy = x.ReviewedBy,
                ReviewedAt = x.ReviewedAt,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);

    async Task<IReadOnlyCollection<BillTag>> ITagReadRepository.GetBillBindings(Guid tagId, CancellationToken cancellationToken)
        => await reader.Read<BillTag>()
            .Where(x => x.TagId == tagId)
            .ToListAsync(cancellationToken);

    async Task<IReadOnlyCollection<VoteTag>> ITagReadRepository.GetVoteBindings(Guid tagId, CancellationToken cancellationToken)
        => await reader.Read<VoteTag>()
            .Where(x => x.TagId == tagId)
            .ToListAsync(cancellationToken);

    async Task<IReadOnlyCollection<TagRuleDbModel>> ITagReadRepository.GetRules(CancellationToken cancellationToken)
        => await ProjectRules(reader.Read<TagRule>()
                .NotDeletedAt()
                .Where(x => !x.Tag.DeletedAt.HasValue))
            .ToListAsync(cancellationToken);

    Task<TagRuleDbModel?> ITagReadRepository.GetRuleById(Guid id, CancellationToken cancellationToken)
        => ProjectRules(reader.Read<TagRule>().NotDeletedAt().Where(x => x.Id == id && !x.Tag.DeletedAt.HasValue))
            .FirstOrDefaultAsync(cancellationToken);

    async Task<IReadOnlyCollection<BillTitleDbModel>> ITagReadRepository.GetBillTitles(int maxBills, CancellationToken cancellationToken)
    {
        var votes = reader.Read<Vote>().NotDeletedAt();
        IQueryable<Bill> bills = reader.Read<Bill>()
            .NotDeletedAt()
            .Where(bill => votes.Any(vote => vote.BillId == bill.Id))
            .OrderBy(bill => bill.Number);
        if (maxBills > 0)
        {
            bills = bills.Take(maxBills);
        }

        var rows = await (from vote in votes
                          join bill in bills on vote.BillId equals (Guid?)bill.Id
                          select new BillTitleDbModel
                          {
                              BillId = bill.Id,
                              Title = vote.Title,
                          })
            .ToListAsync(cancellationToken);
        return rows
            .GroupBy(x => new { x.BillId, x.Title })
            .Select(group => group.First())
            .ToList();
    }

    async Task<IReadOnlyCollection<BillTag>> ITagReadRepository.GetBillBindings(IReadOnlyCollection<Guid> tagIds, CancellationToken cancellationToken)
    {
        if (tagIds.Count == 0)
        {
            return [];
        }

        return await reader.Read<BillTag>()
            .Where(x => tagIds.Contains(x.TagId))
            .ToListAsync(cancellationToken);
    }

    async Task<(IReadOnlyCollection<TagAuditDbModel> Items, int TotalCount)> ITagReadRepository.GetAuditPage(int page, int pageSize, string? entityType, string? action, DateOnly? from, DateOnly? to, CancellationToken cancellationToken)
    {
        var query = reader.Read<AuditEntry>();
        if (!string.IsNullOrWhiteSpace(entityType))
        {
            query = query.Where(x => x.EntityType == entityType);
        }

        if (!string.IsNullOrWhiteSpace(action))
        {
            query = query.Where(x => x.Action == action);
        }

        // Границы периода — по московскому времени: записи хранятся в UTC, администратор вводит даты МСК
        if (from is { } fromDate)
        {
            var fromOffset = new DateTimeOffset(fromDate.ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(3));
            query = query.Where(x => x.CreatedAt >= fromOffset);
        }
        if (to is { } toDate)
        {
            var toExclusive = new DateTimeOffset(toDate.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.FromHours(3));
            query = query.Where(x => x.CreatedAt < toExclusive);
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await (from entry in query
                           join user in reader.Read<User>() on entry.UserId equals (Guid?)user.Id into users
                           from user in users.DefaultIfEmpty()
                           orderby entry.CreatedAt descending
                           select new TagAuditDbModel
                           {
                               Id = entry.Id,
                               UserId = entry.UserId,
                               UserName = user == null ? null : user.Login,
                               Role = entry.Role,
                               Action = entry.Action,
                               EntityType = entry.EntityType,
                               EntityId = entry.EntityId,
                               BeforeJson = entry.BeforeJson,
                               AfterJson = entry.AfterJson,
                               Reason = entry.Reason,
                               CreatedAt = entry.CreatedAt,
                           })
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    async Task<IReadOnlyDictionary<Guid, string>> ITagReadRepository.GetBillNumbers(IReadOnlyCollection<Guid> billIds, CancellationToken cancellationToken)
    {
        if (billIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await reader.Read<Bill>()
            .NotDeletedAt()
            .Where(x => billIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Number })
            .ToDictionaryAsync(x => x.Id, x => x.Number, cancellationToken);
    }

    async Task<IReadOnlyDictionary<Guid, string>> ITagReadRepository.GetTagTitles(IReadOnlyCollection<Guid> tagIds, CancellationToken cancellationToken)
    {
        if (tagIds.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await reader.Read<Tag>()
            .NotDeletedAt()
            .Where(x => tagIds.Contains(x.Id))
            .Select(x => new { x.Id, x.Title })
            .ToDictionaryAsync(x => x.Id, x => x.Title, cancellationToken);
    }

    async Task<IReadOnlyDictionary<Guid, long>> ITagReadRepository.GetVoteSiteIds(IReadOnlyCollection<Guid> voteIds, CancellationToken cancellationToken)
    {
        if (voteIds.Count == 0)
        {
            return new Dictionary<Guid, long>();
        }

        return await reader.Read<Vote>()
            .NotDeletedAt()
            .Where(x => voteIds.Contains(x.Id))
            .Select(x => new { x.Id, x.SiteId })
            .ToDictionaryAsync(x => x.Id, x => x.SiteId, cancellationToken);
    }

    async Task<IReadOnlyCollection<TagQuarantineDbModel>> ITagReadRepository.GetQuarantine(int limit, CancellationToken cancellationToken)
        => await reader.Read<ImportQuarantine>()
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .Select(x => new TagQuarantineDbModel
            {
                Id = x.Id,
                Source = x.SourceFile ?? x.SourceUrl,
                SiteId = x.SiteId,
                Reason = x.Reason,
                CreatedAt = x.CreatedAt,
            })
            .ToListAsync(cancellationToken);

    async Task<IReadOnlyCollection<TagQualityVoteDbModel>> ITagReadRepository.GetStageUnknownVotes(int limit, CancellationToken cancellationToken)
        => await reader.Read<Vote>()
            .NotDeletedAt()
            .Where(x => x.Stage == VoteStage.Unknown)
            .OrderByDescending(x => x.VotedAt)
            .Take(limit)
            .Select(x => new TagQualityVoteDbModel
            {
                Id = x.Id,
                SiteId = x.SiteId,
                Title = x.Title,
                Stage = x.Stage,
                StageRaw = x.StageRaw,
                BillNumber = x.Bill == null ? null : x.Bill.Number,
            })
            .ToListAsync(cancellationToken);

    Task<VoteCorrectionDbModel?> ITagReadRepository.GetVoteForCorrection(long siteId, CancellationToken cancellationToken)
        => reader.Read<Vote>()
            .NotDeletedAt()
            .Where(x => x.SiteId == siteId)
            .Select(x => new VoteCorrectionDbModel
            {
                Id = x.Id,
                SiteId = x.SiteId,
                Title = x.Title,
                Stage = x.Stage,
                StageRaw = x.StageRaw,
                BillId = x.BillId,
                BillNumber = x.Bill == null ? null : x.Bill.Number,
            })
            .FirstOrDefaultAsync(cancellationToken);

    async Task<IReadOnlyCollection<TagCorrectionDbModel>> ITagReadRepository.GetCorrections(int limit, CancellationToken cancellationToken)
        => await reader.Read<DataCorrection>()
            .OrderByDescending(x => x.CreatedAt)
            .Take(limit)
            .Select(x => new TagCorrectionDbModel
            {
                Id = x.Id,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                Field = x.Field,
                OldValue = x.OldValue,
                NewValue = x.NewValue,
                Reason = x.Reason,
                Status = x.Status,
                CreatedBy = x.CreatedBy,
                ReviewedBy = x.ReviewedBy,
                CreatedAt = x.CreatedAt,
            })
            .ToListAsync(cancellationToken);

    Task<DataCorrection?> ITagReadRepository.GetCorrectionById(Guid id, CancellationToken cancellationToken)
        => reader.Read<DataCorrection>()
            .Where(x => x.Id == id)
            .Select(x => new DataCorrection
            {
                Id = x.Id,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                Field = x.Field,
                OldValue = x.OldValue,
                NewValue = x.NewValue,
                Reason = x.Reason,
                Status = x.Status,
                CreatedBy = x.CreatedBy,
                ReviewedBy = x.ReviewedBy,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);

    Task<Vote?> ITagReadRepository.GetVoteEntityForEdit(long siteId, CancellationToken cancellationToken)
        => reader.Read<Vote>()
            .NotDeletedAt()
            .Where(x => x.SiteId == siteId)
            .Select(x => new Vote
            {
                Id = x.Id,
                RowId = x.RowId,
                SiteId = x.SiteId,
                Title = x.Title,
                VotedAt = x.VotedAt,
                UtcOffsetMinutes = x.UtcOffsetMinutes,
                ConvocationId = x.ConvocationId,
                BillId = x.BillId,
                Stage = x.Stage,
                StageRaw = x.StageRaw,
                Outcome = x.Outcome,
                AcceptCountTotal = x.AcceptCountTotal,
                DeclineCountTotal = x.DeclineCountTotal,
                AbstainCountTotal = x.AbstainCountTotal,
                NoneCountTotal = x.NoneCountTotal,
                AcceptPercentSite = x.AcceptPercentSite,
                HasResults = x.HasResults,
                Source = x.Source,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
                DeletedAt = x.DeletedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);

    Task<DataCorrection?> ITagReadRepository.GetLaterAppliedCorrection(DataCorrection correction, CancellationToken cancellationToken)
        => reader.Read<DataCorrection>()
            .Where(x => x.EntityType == correction.EntityType
                        && x.EntityId == correction.EntityId
                        && x.Field == correction.Field
                        && x.Status == CorrectionStatus.Applied
                        && x.CreatedAt > correction.CreatedAt)
            .Select(x => new DataCorrection
            {
                Id = x.Id,
                EntityType = x.EntityType,
                EntityId = x.EntityId,
                Field = x.Field,
                OldValue = x.OldValue,
                NewValue = x.NewValue,
                Reason = x.Reason,
                Status = x.Status,
                CreatedBy = x.CreatedBy,
                ReviewedBy = x.ReviewedBy,
                CreatedAt = x.CreatedAt,
                UpdatedAt = x.UpdatedAt,
            })
            .FirstOrDefaultAsync(cancellationToken);

    private static IQueryable<TagDbModel> ProjectTags(IQueryable<Tag> query)
        => query.Select(x => new TagDbModel
        {
            Id = x.Id,
            Slug = x.Slug,
            Title = x.Title,
            Aspect = x.Aspect,
            Sentiment = x.Sentiment,
            Description = x.Description,
            Status = x.Status,
            MergedIntoTagId = x.MergedIntoTagId,
            IsExperimental = x.IsExperimental,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt,
        });

    private static IQueryable<TagRuleDbModel> ProjectRules(IQueryable<TagRule> query)
        => query.Select(x => new TagRuleDbModel
        {
            Id = x.Id,
            TagId = x.TagId,
            TagSlug = x.Tag.Slug,
            TagTitle = x.Tag.Title,
            TagIsExperimental = x.Tag.IsExperimental,
            TagStatus = x.Tag.Status,
            Pattern = x.Pattern,
            ExcludePattern = x.ExcludePattern,
            ContextStems = x.ContextStems,
            ContextWindow = x.ContextWindow,
            Weight = x.Weight,
            Field = x.Field,
            Enabled = x.Enabled,
            CreatedBy = x.CreatedBy,
            LastRunAt = x.LastRunAt,
            MethodVersion = x.MethodVersion,
            CreatedAt = x.CreatedAt,
            UpdatedAt = x.UpdatedAt,
        });
}