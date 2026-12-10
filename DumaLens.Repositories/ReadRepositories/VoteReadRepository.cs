using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Entities.Contracts.Enums;
using DumaLens.Repositories.Contracts.Enums;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Repositories.Search;
using Microsoft.EntityFrameworkCore;
using NpgsqlTypes;

namespace DumaLens.Repositories.ReadRepositories;

/// <inheritdoc cref="IVoteReadRepository"/>
public class VoteReadRepository : IVoteReadRepository, IRepositoryAnchor
{
    /// <summary>
    /// Конфигурация полнотекстового поиска (русская морфология, ADR-1)
    /// </summary>
    private const string TextSearchConfig = "russian";

    private readonly IReader reader;

    /// <summary>
    /// Конструктор
    /// </summary>
    public VoteReadRepository(IReader reader)
    {
        this.reader = reader;
    }

    async Task<VoteSearchPageDbModel> IVoteReadRepository.Search(VoteSearchSpec spec, CancellationToken cancellationToken)
    {
        var query = reader.Read<Vote>().NotDeletedAt();
        // FTS-функция строится ВНУТРИ дерева выражений: вызов EF.Functions вне лямбды
        // выполняется на клиенте и бросает InvalidOperationException (client-evaluation).
        // Префиксные лексемы (алкоголь:* → алкогол:*) объединяют существительные и прилагательные (П-4)
        var tsQueryText = RussianTsQueryBuilder.Build(spec.Query);
        if (tsQueryText != null)
        {
            query = query.Where(x => EF.Property<NpgsqlTsVector>(x, "TitleSearch").Matches(EF.Functions.ToTsQuery(TextSearchConfig, tsQueryText)));
        }
        if (spec.ConvocationId is { } convocationId)
        {
            query = query.Where(x => x.ConvocationId == convocationId);
        }
        if (spec.BillId is { } billId)
        {
            query = query.Where(x => x.BillId == billId);
        }
        if (spec.Stage is { } stage)
        {
            query = query.Where(x => x.Stage == stage);
        }
        if (spec.Outcome is { } outcome)
        {
            query = query.Where(x => x.Outcome == outcome);
        }
        if (spec.HasResults is { } hasResults)
        {
            query = query.Where(x => x.HasResults == hasResults);
        }
        // Официальные признаки (v1.1): код верхнего уровня фильтрует по вычисленному TopCode,
        // остальные — точным кодом (путь в карточке бывает неполным, префиксный LIKE не используется)
        var branches = reader.Read<BillLegalBranch>().NotDeletedAt();
        if (spec.LegalBranch is { Length: > 0 } legalBranch)
        {
            if (legalBranch.EndsWith(".000.000", StringComparison.Ordinal))
            {
                var topCode = legalBranch[..3];
                query = query.Where(x => branches.Any(b => b.BillId == x.BillId && b.TopCode == topCode));
            }
            else
            {
                query = query.Where(x => branches.Any(b => b.BillId == x.BillId && b.Code == legalBranch));
            }
        }
        if (spec.ThematicBlockId is { } topicId)
        {
            var blocks = reader.Read<BillThematicBlock>();
            query = query.Where(x => blocks.Any(b => b.BillId == x.BillId && b.TopicId == topicId));
        }
        // Редакционные теги (v1.1): только привязки approved у тегов active; наследование
        // от законопроекта (BillTags) и собственные привязки голосования (VoteTags)
        if (spec.TagSlugs.Count > 0)
        {
            var activeTags = reader.Read<Tag>()
                .NotDeletedAt()
                .Where(x => x.Status == TagStatus.Active && spec.TagSlugs.Contains(x.Slug));
            if (spec.TagAspect is { } tagAspect)
            {
                activeTags = activeTags.Where(x => x.Aspect == tagAspect);
            }

            var approvedBillTags = reader.Read<BillTag>().Where(x => x.Status == TagBindingStatus.Approved);
            var approvedVoteTags = reader.Read<VoteTag>().Where(x => x.Status == TagBindingStatus.Approved);
            if (spec.TagsModeAll)
            {
                // tagsMode=all: каждый перечисленный тег должен иметь approved-привязку
                foreach (var slug in spec.TagSlugs)
                {
                    var slugTagIds = activeTags.Where(x => x.Slug == slug).Select(x => x.Id);
                    query = query.Where(x => approvedBillTags.Any(b => b.BillId == x.BillId && slugTagIds.Contains(b.TagId))
                        || approvedVoteTags.Any(v => v.VoteId == x.Id && slugTagIds.Contains(v.TagId)));
                }
            }
            else
            {
                // По умолчанию — ИЛИ: достаточно одной approved-привязки к любому из тегов
                var tagIds = activeTags.Select(x => x.Id);
                query = query.Where(x => approvedBillTags.Any(b => b.BillId == x.BillId && tagIds.Contains(b.TagId))
                    || approvedVoteTags.Any(v => v.VoteId == x.Id && tagIds.Contains(v.TagId)));
            }
        }
        // Дата голосования — московская: сравниваем мгновенное время, сдвинутое на историческое смещение,
        // с границами суток (точное включение обеих границ независимо от смещения +03:00/+04:00)
        if (spec.DateFrom is { } dateFrom)
        {
            var from = new DateTimeOffset(dateFrom.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(x => x.VotedAt.AddMinutes(x.UtcOffsetMinutes) >= from);
        }
        if (spec.DateTo is { } dateTo)
        {
            var to = new DateTimeOffset(dateTo.AddDays(1).ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
            query = query.Where(x => x.VotedAt.AddMinutes(x.UtcOffsetMinutes) < to);
        }
        var importances = reader.Read<BillImportance>();
        if (spec.MinExpertImportance is { } minImportance)
        {
            // Голосования без законопроекта в фильтр не попадают: оценка ставится законопроекту
            query = query.Where(x => x.BillId != null
                && importances.Any(i => i.BillId == x.BillId!.Value && i.ExpertScore >= minImportance));
        }
        var stats = reader.Read<VoteFactionStats>();
        foreach (var condition in spec.FactionConditions)
        {
            query = ApplyFactionCondition(query, stats, condition);
        }
        // Порционный экспорт уже знает размер выборки: COUNT по всему фильтру на каждую порцию не нужен
        var totalCount = spec.SkipCount ? 0 : await query.CountAsync(cancellationToken);
        var branchSummary = spec.SummaryTopLevelBranch
            ? await BuildBranchSummary(query, branches, cancellationToken)
            : [];
        var items = await ApplySort(query, spec.Sort, tsQueryText)
            .Skip((spec.Page - 1) * spec.PageSize)
            .Take(spec.PageSize)
            .Select(x => new VoteSearchDbModel
            {
                Id = x.Id,
                SiteId = x.SiteId,
                Title = x.Title,
                VotedAt = x.VotedAt,
                UtcOffsetMinutes = x.UtcOffsetMinutes,
                ConvocationNumber = x.Convocation.Number,
                BillNumber = x.Bill != null ? x.Bill.Number : null,
                Stage = x.Stage,
                Outcome = x.Outcome,
                AcceptCount = x.AcceptCountTotal,
                DeclineCount = x.DeclineCountTotal,
                AbstainCount = x.AbstainCountTotal,
                NoneCount = x.NoneCountTotal,
                HasResults = x.HasResults,
                ExpertScore = x.BillId == null
                    ? null
                    : importances.Where(i => i.BillId == x.BillId!.Value).Select(i => (decimal?)i.ExpertScore).FirstOrDefault(),
            })
            .ToListAsync(cancellationToken);
        await AttachFactionStats(items, cancellationToken);
        return new VoteSearchPageDbModel
        {
            TotalCount = totalCount,
            Page = spec.Page,
            PageSize = spec.PageSize,
            Items = items,
            BranchSummary = branchSummary,
        };
    }

    /// <summary>
    /// Строит сводку по разделам отрасли: число голосований в каждом разделе отфильтрованной выборки
    /// </summary>
    /// <remarks>
    /// Голосование учитывается в каждом разделе своей отрасли (у законопроекта их может быть несколько),
    /// поэтому сумма счётчиков может превышать общее число голосований. Учитываются только голосования
    /// с законопроектом и строки с вычисленным TopCode; названия разделов берутся из справочника классификатора.
    /// </remarks>
    private async Task<IReadOnlyCollection<VoteBranchSummaryDbModel>> BuildBranchSummary(
        IQueryable<Vote> query,
        IQueryable<BillLegalBranch> branches,
        CancellationToken cancellationToken)
    {
        var rows = await (from vote in query
                          join branch in branches on vote.BillId equals (Guid?)branch.BillId
                          where branch.TopCode != null
                          group vote by branch.TopCode into grouped
                          select new
                          {
                              TopCode = grouped.Key!,
                              Count = grouped.Select(x => x.Id).Distinct().Count(),
                          })
            .OrderByDescending(x => x.Count)
            .ThenBy(x => x.TopCode)
            .ToListAsync(cancellationToken);
        if (rows.Count == 0)
        {
            return [];
        }
        var sectionCodes = rows.Select(x => x.TopCode + ".000.000").ToList();
        var titles = await reader.Read<ClassifierCode>()
            .Where(x => sectionCodes.Contains(x.Code))
            .ToDictionaryAsync(x => x.Code, x => x.Name, cancellationToken);
        return rows
            .Select(row => new VoteBranchSummaryDbModel
            {
                TopCode = row.TopCode,
                Title = titles.TryGetValue(row.TopCode + ".000.000", out var title) ? title : $"Раздел {row.TopCode} (вне справочника)",
                Count = row.Count,
            })
            .ToList();
    }

    /// <summary>
    /// Добавляет условие EXISTS по фракционной строке: результат, база и оператор задают колонку процента и сравнение
    /// </summary>
    /// <remarks>
    /// NULL-процент (пустой состав, никто не голосовал) сравнению не удовлетворяет — ни в SQL, ни в LINQ to Objects.
    /// Явный перебор колонок вместо composition выражений: каждая ветка гарантированно транслируется в SQL.
    /// </remarks>
    async Task<VoteDetailsDbModel?> IVoteReadRepository.GetDetailsBySiteId(long siteId, CancellationToken cancellationToken)
    {
        var vote = await reader.Read<Vote>()
            .NotDeletedAt()
            .Where(x => x.SiteId == siteId)
            .Select(x => new VoteDetailsDbModel
            {
                Id = x.Id,
                RowId = x.RowId,
                SiteId = x.SiteId,
                Title = x.Title,
                VotedAt = x.VotedAt,
                UtcOffsetMinutes = x.UtcOffsetMinutes,
                ConvocationNumber = x.Convocation.Number,
                BillNumber = x.Bill != null ? x.Bill.Number : null,
                Stage = x.Stage,
                StageRaw = x.StageRaw,
                Outcome = x.Outcome,
                AcceptCount = x.AcceptCountTotal,
                DeclineCount = x.DeclineCountTotal,
                AbstainCount = x.AbstainCountTotal,
                NoneCount = x.NoneCountTotal,
                AcceptPercentSite = x.AcceptPercentSite,
                HasResults = x.HasResults,
                Source = x.Source,
                ExpertScore = x.BillId == null
                    ? null
                    : reader.Read<BillImportance>().Where(i => i.BillId == x.BillId!.Value).Select(i => (decimal?)i.ExpertScore).FirstOrDefault(),
            })
            .FirstOrDefaultAsync(cancellationToken);
        if (vote == null)
        {
            return null;
        }
        await AttachFactionStats(new List<VoteSearchDbModel> { vote }, cancellationToken);
        vote.DeputyVotes = await reader.Read<DeputyVote>()
            .Where(x => x.VoteId == vote.RowId)
            .Select(x => new DeputyVoteDbModel
            {
                DeputySiteId = x.Deputy.SiteId,
                FullName = x.Deputy.FullName,
                SortName = x.Deputy.SortName,
                FactionCode = x.FactionPeriod != null ? x.FactionPeriod.Faction.Code : null,
                FactionTitle = x.FactionPeriod != null ? x.FactionPeriod.Title : null,
                Result = x.Result,
            })
            .OrderBy(x => x.SortName)
            .ThenBy(x => x.DeputySiteId)
            .ToReadOnlyCollectionAsync(cancellationToken);
        return vote;
    }

    private static IQueryable<Vote> ApplyFactionCondition(IQueryable<Vote> query, IQueryable<VoteFactionStats> stats, VoteFactionConditionSpec condition)
    {
        var factionId = condition.FactionId;
        var threshold = condition.Threshold;
        return (condition.Result, condition.Basis, condition.Operator) switch
        {
            (VoteResult.Accept, PercentBasis.Members, ComparisonOperator.Gte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.AcceptPctMembers >= threshold)),
            (VoteResult.Accept, PercentBasis.Members, ComparisonOperator.Lte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.AcceptPctMembers <= threshold)),
            (VoteResult.Accept, PercentBasis.Voted, ComparisonOperator.Gte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.AcceptPctVoted >= threshold)),
            (VoteResult.Accept, PercentBasis.Voted, ComparisonOperator.Lte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.AcceptPctVoted <= threshold)),
            (VoteResult.Decline, PercentBasis.Members, ComparisonOperator.Gte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.DeclinePctMembers >= threshold)),
            (VoteResult.Decline, PercentBasis.Members, ComparisonOperator.Lte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.DeclinePctMembers <= threshold)),
            (VoteResult.Decline, PercentBasis.Voted, ComparisonOperator.Gte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.DeclinePctVoted >= threshold)),
            (VoteResult.Decline, PercentBasis.Voted, ComparisonOperator.Lte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.DeclinePctVoted <= threshold)),
            (VoteResult.Abstain, PercentBasis.Members, ComparisonOperator.Gte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.AbstainPctMembers >= threshold)),
            (VoteResult.Abstain, PercentBasis.Members, ComparisonOperator.Lte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.AbstainPctMembers <= threshold)),
            (VoteResult.Abstain, PercentBasis.Voted, ComparisonOperator.Gte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.AbstainPctVoted >= threshold)),
            (VoteResult.Abstain, PercentBasis.Voted, ComparisonOperator.Lte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.AbstainPctVoted <= threshold)),
            (VoteResult.None, PercentBasis.Members, ComparisonOperator.Gte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.NonePctMembers >= threshold)),
            (VoteResult.None, PercentBasis.Members, ComparisonOperator.Lte) => query.Where(x => stats.Any(s => s.VoteId == x.Id && s.FactionId == factionId && s.NonePctMembers <= threshold)),
            _ => throw new ArgumentOutOfRangeException(nameof(condition), condition, "Недопустимое сочетание результата, базы и оператора (none+voted запрещено контрактом)"),
        };
    }

    /// <summary>
    /// Применяет сортировку; при равенстве ключа — по идентификатору (стабильная пагинация)
    /// </summary>
    private IQueryable<Vote> ApplySort(IQueryable<Vote> query, VoteSearchSort sort, string? tsQueryText)
        => sort switch
        {
            VoteSearchSort.DateAsc => query.OrderBy(x => x.VotedAt).ThenBy(x => x.Id),
            VoteSearchSort.Relevance when tsQueryText != null => query.OrderByDescending(x => EF.Property<NpgsqlTsVector>(x, "TitleSearch").Rank(EF.Functions.ToTsQuery(TextSearchConfig, tsQueryText))).ThenBy(x => x.Id),
            VoteSearchSort.AcceptCountDesc => query.OrderByDescending(x => x.AcceptCountTotal).ThenBy(x => x.Id),
            // PostgreSQL сортирует DESC с NULL первыми: явный ключ «есть оценка» ставит
            // голосования без важности в конец (05-architecture.md §3.4)
            VoteSearchSort.ImportanceDesc => query
                .OrderBy(x => x.BillId != null && reader.Read<BillImportance>().Any(i => i.BillId == x.BillId!.Value) ? 0 : 1)
                .ThenByDescending(x => x.BillId == null
                    ? null
                    : reader.Read<BillImportance>().Where(i => i.BillId == x.BillId!.Value).Select(i => (decimal?)i.ExpertScore).FirstOrDefault())
                .ThenByDescending(x => x.VotedAt)
                .ThenBy(x => x.Id),
            _ => query.OrderByDescending(x => x.VotedAt).ThenBy(x => x.Id),
        };

    Task<IReadOnlyCollection<VoteSummaryDbModel>> IVoteReadRepository.GetSummariesBySiteIds(IReadOnlyCollection<long> siteIds, CancellationToken cancellationToken)
    {
        if (siteIds.Count == 0)
        {
            return Task.FromResult<IReadOnlyCollection<VoteSummaryDbModel>>([]);
        }
        var values = siteIds.ToList();
        return reader.Read<Vote>()
            .NotDeletedAt()
            .Where(x => values.Contains(x.SiteId))
            .Select(x => new VoteSummaryDbModel
            {
                SiteId = x.SiteId,
                Title = x.Title,
                VotedAt = x.VotedAt,
                UtcOffsetMinutes = x.UtcOffsetMinutes,
                BillNumber = x.Bill != null ? x.Bill.Number : null,
                Stage = x.Stage,
                Outcome = x.Outcome,
                ExpertScore = x.BillId == null
                    ? null
                    : reader.Read<BillImportance>().Where(i => i.BillId == x.BillId!.Value).Select(i => (decimal?)i.ExpertScore).FirstOrDefault(),
            })
            .ToReadOnlyCollectionAsync(cancellationToken);
    }

    /// <summary>
    /// Догружает фракционные строки страницы отдельным запросом по идентификаторам (проекции вместо Include)
    /// </summary>
    private async Task AttachFactionStats(List<VoteSearchDbModel> items, CancellationToken cancellationToken)
    {
        if (items.Count == 0)
        {
            return;
        }
        var voteIds = items.Select(x => x.Id).ToList();
        var stats = await reader.Read<VoteFactionStats>()
            .Where(x => voteIds.Contains(x.VoteId))
            .Select(x => new VoteFactionStatsDbModel
            {
                VoteId = x.VoteId,
                FactionId = x.FactionId,
                FactionCode = x.Faction.Code,
                FactionTitle = x.Faction.Title,
                MemberCount = x.MemberCount,
                VotedCount = x.VotedCount,
                AcceptCount = x.AcceptCount,
                DeclineCount = x.DeclineCount,
                AbstainCount = x.AbstainCount,
                NoneCount = x.NoneCount,
                AcceptPctMembers = x.AcceptPctMembers,
                DeclinePctMembers = x.DeclinePctMembers,
                AbstainPctMembers = x.AbstainPctMembers,
                NonePctMembers = x.NonePctMembers,
                AcceptPctVoted = x.AcceptPctVoted,
                DeclinePctVoted = x.DeclinePctVoted,
                AbstainPctVoted = x.AbstainPctVoted,
            })
            .OrderBy(x => x.FactionCode)
            .ThenBy(x => x.FactionId)
            .ToListAsync(cancellationToken);
        var statsByVote = stats
            .GroupBy(x => x.VoteId)
            .ToDictionary(x => x.Key, x => (IReadOnlyCollection<VoteFactionStatsDbModel>)x.ToList());
        foreach (var item in items)
        {
            item.FactionStats = statsByVote.TryGetValue(item.Id, out var rows) ? rows : [];
        }
    }
}