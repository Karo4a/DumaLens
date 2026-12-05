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
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DumaLens.Services.Tags;

/// <inheritdoc cref="ITagRuleService"/>
public class TagRuleService : ITagRuleService, IServiceAnchor
{
    private readonly IValidateService validateService;
    private readonly ITagReadRepository tagReadRepository;
    private readonly ITagRuleWriteRepository tagRuleWriteRepository;
    private readonly IBillTagWriteRepository billTagWriteRepository;
    private readonly IAuditService auditService;
    private readonly IUnitOfWork unitOfWork;
    private readonly IDateTimeProvider dateTimeProvider;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public TagRuleService(
        IValidateService validateService,
        ITagReadRepository tagReadRepository,
        ITagRuleWriteRepository tagRuleWriteRepository,
        IBillTagWriteRepository billTagWriteRepository,
        IAuditService auditService,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IMapper mapper)
    {
        this.validateService = validateService;
        this.tagReadRepository = tagReadRepository;
        this.tagRuleWriteRepository = tagRuleWriteRepository;
        this.billTagWriteRepository = billTagWriteRepository;
        this.auditService = auditService;
        this.unitOfWork = unitOfWork;
        this.dateTimeProvider = dateTimeProvider;
        this.mapper = mapper;
    }

    async Task<IReadOnlyCollection<TagRuleModel>> ITagRuleService.GetRules(CancellationToken cancellationToken)
    {
        var rules = await tagReadRepository.GetRules(cancellationToken);
        return mapper.Map<IReadOnlyCollection<TagRuleModel>>(rules);
    }

    async Task<TagRuleModel> ITagRuleService.Create(CreateTagRuleModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var tag = await tagReadRepository.GetBySlug(model.TagSlug.Trim().ToLowerInvariant(), cancellationToken)
            ?? throw new DumaLensNotFoundException($"Тег «{model.TagSlug}» не найден");
        if (tag.Status != TagStatus.Active)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(model.TagSlug), "Правило можно завести только для действующего тега")]);
        }

        // Экспериментальный тег правил не запрещает: привязка останется pending и не будет автоутверждена.
        var rule = new TagRule
        {
            TagId = tag.Id,
            Pattern = model.Pattern.Trim(),
            ExcludePattern = NormalizeOptional(model.ExcludePattern),
            ContextStems = NormalizeStems(model.ContextStems),
            ContextWindow = model.ContextWindow,
            Weight = model.Weight,
            Field = model.Field.Trim(),
            Enabled = model.Enabled,
            CreatedBy = user.UserId,
            MethodVersion = TagValidationConstants.MethodVersion,
        };
        tagRuleWriteRepository.Add(rule);
        await auditService.Record(
            user,
            TagValidationConstants.AuditRuleCreate,
            TagValidationConstants.EntityRule,
            rule.Id.ToString(),
            null,
            AuditSnapshot.ToJson(new { Tag = tag.Slug, rule.Pattern, rule.ExcludePattern, rule.ContextStems, rule.ContextWindow, rule.Weight, rule.Field, rule.Enabled }),
            null,
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(rule, tag);
    }

    async Task<TagRuleModel> ITagRuleService.Update(Guid id, UpdateTagRuleModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var existing = await tagReadRepository.GetRuleById(id, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Правило {id} не найдено");
        if (existing.TagStatus != TagStatus.Active)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(existing.TagSlug), "Правило неактивного тега изменить нельзя: тег объединён или архивирован")]);
        }

        var before = AuditSnapshot.ToJson(new { existing.Pattern, existing.ExcludePattern, existing.ContextStems, existing.ContextWindow, existing.Weight, existing.Field, existing.Enabled });
        var rule = ToEntity(existing);
        rule.Pattern = model.Pattern.Trim();
        rule.ExcludePattern = NormalizeOptional(model.ExcludePattern);
        rule.ContextStems = NormalizeStems(model.ContextStems);
        rule.ContextWindow = model.ContextWindow;
        rule.Weight = model.Weight;
        rule.Field = model.Field.Trim();
        rule.Enabled = model.Enabled;
        tagRuleWriteRepository.Edit(rule);
        await auditService.Record(
            user,
            TagValidationConstants.AuditRuleUpdate,
            TagValidationConstants.EntityRule,
            id.ToString(),
            before,
            AuditSnapshot.ToJson(new { rule.Pattern, rule.ExcludePattern, rule.ContextStems, rule.ContextWindow, rule.Weight, rule.Field, rule.Enabled }),
            null,
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Map(rule, existing);
    }

    async Task<TagRuleApplyResultModel> ITagRuleService.Apply(ApplyTagRulesModel model, CurrentUserModel? user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        if (model.Resync && model.RuleIds is { Count: > 0 })
        {
            // Доказательства собираются только по отобранным правилам, поэтому resync снял бы
            // привязки, созданные другими правилами тех же тегов
            throw new DumaLensValidationException([InvalidateItemModel.New(
                nameof(model.RuleIds),
                "Снятие привязок (resync) выполняется только по полному набору правил: укажите их без ограничения набора")]);
        }

        var allRules = await tagReadRepository.GetRules(cancellationToken);
        var rules = allRules
            .Where(rule => rule.Enabled && rule.TagStatus == TagStatus.Active)
            .Where(rule => model.RuleIds == null || model.RuleIds.Contains(rule.Id))
            .ToList();
        var result = new TagRuleApplyResultModel { DryRun = model.DryRun };
        if (rules.Count == 0)
        {
            return result;
        }

        ValidatePatterns(rules);
        var matcher = new TagRuleMatcher(rules);
        var titles = await tagReadRepository.GetBillTitles(model.MaxBills, cancellationToken);
        var billIds = titles.Select(x => x.BillId).Distinct().ToList();
        result.BillsScanned = billIds.Count;

        var matchesByRule = rules.ToDictionary(rule => rule.Id, _ => 0);
        var createdByRule = rules.ToDictionary(rule => rule.Id, _ => 0);
        var samplesByRule = rules.ToDictionary(rule => rule.Id, _ => new List<string>());
        var evidence = new Dictionary<(Guid BillId, Guid TagId), Evidence>();
        foreach (var row in titles)
        {
            var title = TitleNormalizer.Normalize(row.Title);
            if (title.Length == 0 || TitleNormalizer.IsProcedural(title))
            {
                continue;
            }

            var hits = matcher.Match(title);
            foreach (var hit in hits)
            {
                matchesByRule[hit.RuleId]++;
                var samples = samplesByRule[hit.RuleId];
                if (samples.Count < 3 && !samples.Contains(title))
                {
                    samples.Add(title);
                }
            }

            foreach (var group in hits.GroupBy(hit => hit.TagId))
            {
                if (!evidence.TryGetValue((row.BillId, group.Key), out var item))
                {
                    item = new Evidence();
                    evidence[(row.BillId, group.Key)] = item;
                }

                foreach (var hit in group)
                {
                    item.Add(hit);
                }
            }
        }

        var tagIds = rules.Select(rule => rule.TagId).Distinct().ToList();
        var existing = await tagReadRepository.GetBillBindings(tagIds, cancellationToken);
        var existingByKey = existing.ToDictionary(binding => (binding.BillId, binding.TagId));
        var now = dateTimeProvider.UtcNow();
        var created = new List<BillTag>();
        var createdByTag = rules.GroupBy(rule => rule.TagId).ToDictionary(group => group.Key, _ => 0);
        foreach (var ((billId, tagId), item) in evidence)
        {
            var confidence = TagConfidence.Compute(item.Weights, item.HasFocus);
            if (existingByKey.TryGetValue((billId, tagId), out var existingBinding))
            {
                // Существующая привязка в любом статусе остаётся как есть (идемпотентность);
                // пересчёт уверенности — только по флагу и только для pending автоматических привязок
                if (model.Recompute
                    && !model.DryRun
                    && existingBinding.Source == TagBindingSource.AutoKeyword
                    && existingBinding.Status == TagBindingStatus.Pending
                    && (existingBinding.Confidence != confidence || existingBinding.EvidenceCount != item.RuleIds.Count))
                {
                    existingBinding.Confidence = confidence;
                    existingBinding.EvidenceCount = item.RuleIds.Count;
                    billTagWriteRepository.Edit(existingBinding);
                    result.RecomputedBindings++;
                }

                result.SkippedBindings++;
                continue;
            }

            if (confidence < model.MinConfidence)
            {
                result.BelowThreshold++;
                continue;
            }

            result.CreatedBindings++;
            createdByTag[tagId]++;
            foreach (var ruleId in item.RuleIds)
            {
                createdByRule[ruleId]++;
            }

            created.Add(new BillTag
            {
                BillId = billId,
                TagId = tagId,
                Status = TagBindingStatus.Pending,
                Source = TagBindingSource.AutoKeyword,
                AssignedBy = null,
                Justification = Trim(item.Justification()),
                Confidence = confidence,
                EvidenceCount = item.RuleIds.Count,
                MethodVersion = TagValidationConstants.MethodVersion,
                ReviewedBy = null,
                ReviewedAt = null,
                CreatedAt = now,
                UpdatedAt = now,
            });
        }

        result.Tags = rules
            .GroupBy(rule => rule.TagId)
            .Select(group => new TagRuleApplyTagModel
            {
                TagSlug = group.First().TagSlug,
                TagTitle = group.First().TagTitle,
                IsExperimental = group.First().TagIsExperimental,
                Created = createdByTag[group.Key],
            })
            .OrderByDescending(item => item.Created)
            .ToList();
        result.Rules = rules
            .Select(rule => new TagRuleApplyItemModel
            {
                RuleId = rule.Id,
                TagSlug = rule.TagSlug,
                TagTitle = rule.TagTitle,
                Pattern = rule.Pattern,
                Matches = matchesByRule[rule.Id],
                Created = createdByRule[rule.Id],
                Samples = samplesByRule[rule.Id],
            })
            .ToList();

        // Снятие доказательства: автоматические привязки сканируемых законопроектов (pending и approved),
        // у которых не осталось ни одного сработавшего правила. Ручные привязки не затрагиваются.
        var scanned = billIds.ToHashSet();
        var staleBindings = existing
            .Where(binding => binding.Source == TagBindingSource.AutoKeyword
                              && binding.Status is TagBindingStatus.Pending or TagBindingStatus.Approved
                              && scanned.Contains(binding.BillId)
                              && !evidence.ContainsKey((binding.BillId, binding.TagId)))
            .ToList();
        result.ResyncedBindings = model.Resync ? staleBindings.Count : 0;

        if (model.DryRun)
        {
            return result;
        }

        foreach (var binding in created)
        {
            billTagWriteRepository.Add(binding);
        }

        if (model.Resync)
        {
            foreach (var binding in staleBindings)
            {
                binding.Status = TagBindingStatus.Rejected;
                binding.Justification = Trim($"{binding.Justification} | снято: правило изменено");
                binding.UpdatedAt = now;
                billTagWriteRepository.Edit(binding);
            }
        }

        foreach (var rule in rules)
        {
            var entity = ToEntity(rule);
            entity.LastRunAt = now;
            tagRuleWriteRepository.Edit(entity);
        }

        var summary = AuditSnapshot.ToJson(new
        {
            result.BillsScanned,
            result.CreatedBindings,
            result.SkippedBindings,
            result.BelowThreshold,
            result.ResyncedBindings,
            result.RecomputedBindings,
            Rules = result.Rules.Select(item => new { item.TagSlug, item.Matches, item.Created }),
        });
        await auditService.Record(user, TagValidationConstants.AuditRuleApply, TagValidationConstants.EntityRule, "all", null, summary, null, cancellationToken);
        if (model.Resync && staleBindings.Count > 0)
        {
            await auditService.Record(
                user,
                TagValidationConstants.AuditRuleResync,
                TagValidationConstants.EntityRule,
                "all",
                null,
                AuditSnapshot.ToJson(new { result.ResyncedBindings }),
                null,
                cancellationToken);
        }

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException { SqlState: "23505" })
        {
            // Второй прогон (модератор и CLI одновременно) создал те же пары «законопроект — тег»
            throw new DumaLensDuplicateException("Привязки уже созданы другим прогоном применения правил: повторите запуск позже");
        }

        return result;
    }

    private static void ValidatePatterns(IReadOnlyCollection<TagRuleDbModel> rules)
    {
        foreach (var rule in rules)
        {
            if (!TagRuleRegex.IsValid(rule.Pattern, out var error))
            {
                throw new DumaLensValidationException([InvalidateItemModel.New(nameof(TagRule.Pattern), $"Правило «{rule.TagSlug}»: {error}")]);
            }

            if (!string.IsNullOrWhiteSpace(rule.ExcludePattern) && !TagRuleRegex.IsValid(rule.ExcludePattern, out var excludeError))
            {
                throw new DumaLensValidationException([InvalidateItemModel.New(nameof(TagRule.ExcludePattern), $"Исключение правила «{rule.TagSlug}»: {excludeError}")]);
            }
        }
    }

    private static string? NormalizeOptional(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string[]? NormalizeStems(IReadOnlyCollection<string>? stems)
        => stems is { Count: > 0 }
            ? stems.Where(stem => !string.IsNullOrWhiteSpace(stem))
                .Select(stem => stem.Trim().ToLowerInvariant())
                .Distinct()
                .ToArray()
            : null;

    private static string? Trim(string? value)
        => string.IsNullOrEmpty(value) || value.Length <= TagValidationConstants.JustificationMaxLength
            ? value
            : value[..TagValidationConstants.JustificationMaxLength];

    private TagRuleModel Map(TagRule rule, TagDbModel tag)
        => new()
        {
            Id = rule.Id,
            TagId = rule.TagId,
            TagSlug = tag.Slug,
            TagTitle = tag.Title,
            IsExperimental = tag.IsExperimental,
            Pattern = rule.Pattern,
            ExcludePattern = rule.ExcludePattern,
            ContextStems = rule.ContextStems,
            ContextWindow = rule.ContextWindow,
            Weight = rule.Weight,
            Field = rule.Field,
            Enabled = rule.Enabled,
            MethodVersion = rule.MethodVersion,
            LastRunAt = rule.LastRunAt,
        };

    private TagRuleModel Map(TagRule rule, TagRuleDbModel source)
        => new()
        {
            Id = rule.Id,
            TagId = rule.TagId,
            TagSlug = source.TagSlug,
            TagTitle = source.TagTitle,
            IsExperimental = source.TagIsExperimental,
            Pattern = rule.Pattern,
            ExcludePattern = rule.ExcludePattern,
            ContextStems = rule.ContextStems,
            ContextWindow = rule.ContextWindow,
            Weight = rule.Weight,
            Field = rule.Field,
            Enabled = rule.Enabled,
            MethodVersion = rule.MethodVersion,
            LastRunAt = rule.LastRunAt,
        };

    private static TagRule ToEntity(TagRuleDbModel model)
        => new()
        {
            Id = model.Id,
            TagId = model.TagId,
            Pattern = model.Pattern,
            ExcludePattern = model.ExcludePattern,
            ContextStems = model.ContextStems,
            ContextWindow = model.ContextWindow,
            Weight = model.Weight,
            Field = model.Field,
            Enabled = model.Enabled,
            CreatedBy = model.CreatedBy,
            LastRunAt = model.LastRunAt,
            MethodVersion = model.MethodVersion,
            CreatedAt = model.CreatedAt,
            UpdatedAt = model.UpdatedAt,
        };

    /// <summary>
    /// Накопленные доказательства привязки: различные правила тега и фрагменты заголовков
    /// </summary>
    private sealed class Evidence
    {
        private readonly List<(string Pattern, string Fragment)> fragments = [];
        private readonly HashSet<string> fragmentsSeen = [];

        /// <summary>
        /// Различные сработавшие правила тега
        /// </summary>
        public HashSet<Guid> RuleIds { get; } = [];

        /// <summary>
        /// Веса правил (по одному на правило)
        /// </summary>
        public List<decimal> Weights { get; } = [];

        /// <summary>
        /// Хотя бы одно совпадение в фокус-части заголовка
        /// </summary>
        public bool HasFocus { get; private set; }

        /// <summary>
        /// Добавляет совпадение
        /// </summary>
        public void Add(TagRuleHit hit)
        {
            if (RuleIds.Add(hit.RuleId))
            {
                Weights.Add(hit.Weight);
            }

            HasFocus |= hit.IsFocus;
            if (fragments.Count < 3 && fragmentsSeen.Add(hit.Fragment))
            {
                fragments.Add((hit.Pattern, hit.Fragment));
            }
        }

        /// <summary>
        /// Обоснование привязки: до трёх пар «правило — фрагмент»
        /// </summary>
        public string Justification()
            => string.Join("; ", fragments.Select(fragment => $"Правило «{fragment.Pattern}»: «{fragment.Fragment}»"));
    }
}