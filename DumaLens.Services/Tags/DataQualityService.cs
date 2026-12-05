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
using System.Globalization;

namespace DumaLens.Services.Tags;

/// <inheritdoc cref="IDataQualityService"/>
public class DataQualityService : IDataQualityService, IServiceAnchor
{
    private const int PageLimit = TagValidationConstants.PageSizeDefault;
    private const string VoteEntityType = "vote";

    private readonly IValidateService validateService;
    private readonly ITagReadRepository tagReadRepository;
    private readonly IVoteWriteRepository voteWriteRepository;
    private readonly IBillReadRepository billReadRepository;
    private readonly IDataCorrectionWriteRepository dataCorrectionWriteRepository;
    private readonly IAuditService auditService;
    private readonly IUnitOfWork unitOfWork;
    private readonly IDateTimeProvider dateTimeProvider;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public DataQualityService(
        IValidateService validateService,
        ITagReadRepository tagReadRepository,
        IVoteWriteRepository voteWriteRepository,
        IBillReadRepository billReadRepository,
        IDataCorrectionWriteRepository dataCorrectionWriteRepository,
        IAuditService auditService,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider,
        IMapper mapper)
    {
        this.validateService = validateService;
        this.tagReadRepository = tagReadRepository;
        this.voteWriteRepository = voteWriteRepository;
        this.billReadRepository = billReadRepository;
        this.dataCorrectionWriteRepository = dataCorrectionWriteRepository;
        this.auditService = auditService;
        this.unitOfWork = unitOfWork;
        this.dateTimeProvider = dateTimeProvider;
        this.mapper = mapper;
    }

    async Task<QualityPageModel> IDataQualityService.GetPage(CancellationToken cancellationToken)
    {
        var quarantine = await tagReadRepository.GetQuarantine(PageLimit, cancellationToken);
        var stageUnknown = await tagReadRepository.GetStageUnknownVotes(PageLimit, cancellationToken);
        var corrections = await tagReadRepository.GetCorrections(PageLimit, cancellationToken);
        return new QualityPageModel
        {
            Quarantine = mapper.Map<IReadOnlyCollection<QuarantineItemModel>>(quarantine),
            StageUnknownVotes = mapper.Map<IReadOnlyCollection<QualityVoteModel>>(stageUnknown),
            Corrections = mapper.Map<IReadOnlyCollection<CorrectionModel>>(corrections),
        };
    }

    async Task IDataQualityService.Apply(ApplyCorrectionModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var vote = await tagReadRepository.GetVoteEntityForEdit(model.SiteId, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Голосование {model.SiteId} не найдено");
        var current = await tagReadRepository.GetVoteForCorrection(model.SiteId, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Голосование {model.SiteId} не найдено");
        var field = model.Field.Trim().ToLowerInvariant();
        var oldValue = await ApplyValue(vote, current, field, model.Value.Trim(), cancellationToken);
        var now = dateTimeProvider.UtcNow();
        voteWriteRepository.Edit(vote);
        dataCorrectionWriteRepository.Add(new DataCorrection
        {
            EntityType = VoteEntityType,
            EntityId = model.SiteId.ToString(CultureInfo.InvariantCulture),
            Field = field,
            OldValue = oldValue,
            NewValue = model.Value.Trim(),
            Reason = model.Reason.Trim(),
            Status = CorrectionStatus.Applied,
            CreatedBy = user.UserId,
            ReviewedBy = null,
            CreatedAt = now,
            UpdatedAt = now,
        });
        await auditService.Record(
            user,
            TagValidationConstants.AuditCorrectionApply,
            VoteEntityType,
            model.SiteId.ToString(CultureInfo.InvariantCulture),
            AuditSnapshot.ToJson(new { Field = field, OldValue = oldValue }),
            AuditSnapshot.ToJson(new { Field = field, NewValue = model.Value.Trim() }),
            model.Reason.Trim(),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    async Task IDataQualityService.Revert(Guid id, string reason, CurrentUserModel user, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(reason), "Причина отката обязательна")]);
        }

        if (reason.Trim().Length > TagValidationConstants.ReasonMaxLength)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(reason), $"Причина отката длиннее {TagValidationConstants.ReasonMaxLength} символов")]);
        }

        var correction = await tagReadRepository.GetCorrectionById(id, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Исправление {id} не найдено");
        if (correction.Status == CorrectionStatus.Reverted)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(correction.Status), "Исправление уже откачено")]);
        }

        // Откат не должен затирать более позднюю правку того же поля
        var laterCorrection = await tagReadRepository.GetLaterAppliedCorrection(correction, cancellationToken);
        if (laterCorrection != null)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(correction.Field), "Поле уже исправлено более поздней коррекцией: сначала откатите её")]);
        }

        if (!long.TryParse(correction.EntityId, NumberStyles.Integer, CultureInfo.InvariantCulture, out var siteId))
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(correction.EntityId), "Идентификатор объекта исправления некорректен")]);
        }

        var vote = await tagReadRepository.GetVoteEntityForEdit(siteId, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Голосование {siteId} не найдено");
        var current = await tagReadRepository.GetVoteForCorrection(siteId, cancellationToken)
            ?? throw new DumaLensNotFoundException($"Голосование {siteId} не найдено");
        await ApplyValue(vote, current, correction.Field, correction.OldValue ?? string.Empty, cancellationToken);
        var now = dateTimeProvider.UtcNow();
        voteWriteRepository.Edit(vote);
        correction.Status = CorrectionStatus.Reverted;
        correction.ReviewedBy = user.UserId;
        correction.UpdatedAt = now;
        dataCorrectionWriteRepository.Edit(correction);
        await auditService.Record(
            user,
            TagValidationConstants.AuditCorrectionRevert,
            VoteEntityType,
            siteId.ToString(CultureInfo.InvariantCulture),
            AuditSnapshot.ToJson(new { correction.Field, OldValue = correction.NewValue }),
            AuditSnapshot.ToJson(new { correction.Field, NewValue = correction.OldValue }),
            reason.Trim(),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<string?> ApplyValue(Vote vote, VoteCorrectionDbModel current, string field, string value, CancellationToken cancellationToken)
    {
        switch (field)
        {
            case TagValidationConstants.CorrectionFieldStage:
                if (!TryParseStage(value, out var stage))
                {
                    throw new DumaLensValidationException([InvalidateItemModel.New(nameof(ApplyCorrectionModel.Value), "Неизвестная стадия голосования")]);
                }

                var oldStage = vote.Stage.ToString();
                vote.Stage = stage;
                return oldStage;
            case TagValidationConstants.CorrectionFieldBill:
                var oldBill = current.BillNumber;
                if (string.IsNullOrWhiteSpace(value))
                {
                    vote.BillId = null;
                    return oldBill;
                }

                var bill = await billReadRepository.GetByNumber(value, cancellationToken)
                    ?? throw new DumaLensNotFoundException($"Законопроект «{value}» не найден");
                vote.BillId = bill.Id;
                return oldBill;
            case TagValidationConstants.CorrectionFieldTitle:
                if (string.IsNullOrWhiteSpace(value))
                {
                    throw new DumaLensValidationException([InvalidateItemModel.New(nameof(ApplyCorrectionModel.Value), "Заголовок не может быть пустым")]);
                }

                var oldTitle = vote.Title;
                vote.Title = value;
                return oldTitle;
            default:
                throw new DumaLensValidationException([InvalidateItemModel.New(nameof(ApplyCorrectionModel.Field), "Поле исправления должно быть stage, bill или title")]);
        }
    }

    private static bool TryParseStage(string token, out VoteStage stage)
    {
        foreach (var name in Enum.GetNames<VoteStage>())
        {
            if (string.Equals(name, token, StringComparison.OrdinalIgnoreCase))
            {
                stage = Enum.Parse<VoteStage>(name);
                return true;
            }
        }

        stage = default;
        return false;
    }
}