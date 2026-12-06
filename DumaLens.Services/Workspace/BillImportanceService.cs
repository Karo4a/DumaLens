using DumaLens.Common.Contracts;
using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Entities.ValidationConstants;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Repositories.Contracts.WriteRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;
using DumaLens.Services.Tags;

namespace DumaLens.Services.Workspace;

/// <inheritdoc cref="IBillImportanceService"/>
public class BillImportanceService : IBillImportanceService, IServiceAnchor
{
    private readonly IValidateService validateService;
    private readonly IBillReadRepository billReadRepository;
    private readonly IBillImportanceReadRepository billImportanceReadRepository;
    private readonly IBillImportanceWriteRepository billImportanceWriteRepository;
    private readonly IAuditService auditService;
    private readonly IUnitOfWork unitOfWork;
    private readonly IDateTimeProvider dateTimeProvider;

    /// <summary>
    /// Конструктор
    /// </summary>
    public BillImportanceService(
        IValidateService validateService,
        IBillReadRepository billReadRepository,
        IBillImportanceReadRepository billImportanceReadRepository,
        IBillImportanceWriteRepository billImportanceWriteRepository,
        IAuditService auditService,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        this.validateService = validateService;
        this.billReadRepository = billReadRepository;
        this.billImportanceReadRepository = billImportanceReadRepository;
        this.billImportanceWriteRepository = billImportanceWriteRepository;
        this.auditService = auditService;
        this.unitOfWork = unitOfWork;
        this.dateTimeProvider = dateTimeProvider;
    }

    async Task<ImportanceModel> IBillImportanceService.Get(string billNumber, CancellationToken cancellationToken)
    {
        var bill = await billReadRepository.GetByNumber(billNumber.Trim(), cancellationToken)
            ?? throw new DumaLensNotFoundException($"Законопроект «{billNumber}» не найден");
        var importance = await billImportanceReadRepository.GetByBillId(bill.Id, cancellationToken);
        return importance == null
            ? new ImportanceModel { BillNumber = bill.Number }
            : Map(importance);
    }

    async Task<ImportanceModel> IBillImportanceService.Set(string billNumber, SetImportanceModel model, CurrentUserModel user, CancellationToken cancellationToken)
    {
        await validateService.Validate(model, cancellationToken);
        var bill = await billReadRepository.GetByNumber(billNumber.Trim(), cancellationToken)
            ?? throw new DumaLensNotFoundException($"Законопроект «{billNumber}» не найден");
        var existing = await billImportanceReadRepository.GetByBillId(bill.Id, cancellationToken);
        var now = dateTimeProvider.UtcNow();
        var justification = model.Justification.Trim();
        var methodologyVersion = model.MethodologyVersion.Trim();

        var entity = new BillImportance
        {
            BillId = bill.Id,
            ExpertScore = model.Score,
            ExpertJustification = justification,
            ExpertAssessedBy = user.UserId,
            ExpertAssessedAt = now,
            MethodologyVersion = methodologyVersion,
            PublicScore = null,
            FinalScore = null,
            VotesCount = null,
            CreatedAt = existing?.CreatedAt ?? default,
        };
        if (existing == null)
        {
            billImportanceWriteRepository.Add(entity);
        }
        else
        {
            billImportanceWriteRepository.Edit(entity);
        }

        var before = existing == null
            ? null
            : AuditSnapshot.ToJson(new
            {
                existing.ExpertScore,
                existing.ExpertJustification,
                existing.ExpertAssessedBy,
                existing.ExpertAssessedAt,
                existing.MethodologyVersion,
            });
        var after = AuditSnapshot.ToJson(new
        {
            entity.ExpertScore,
            entity.ExpertJustification,
            entity.ExpertAssessedBy,
            entity.ExpertAssessedAt,
            entity.MethodologyVersion,
        });
        await auditService.Record(
            user,
            ImportanceValidationConstants.AuditImportanceSet,
            ImportanceValidationConstants.EntityBillImportance,
            bill.Id.ToString(),
            before,
            after,
            justification,
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await ((IBillImportanceService)this).Get(bill.Number, cancellationToken);
    }

    private static ImportanceModel Map(BillImportanceDbModel model)
        => new()
        {
            BillNumber = model.BillNumber,
            ExpertScore = model.ExpertScore,
            ExpertJustification = model.ExpertJustification,
            ExpertAssessedBy = model.ExpertAssessedBy,
            ExpertAssessedByName = model.ExpertAssessedByName,
            ExpertAssessedAt = model.ExpertAssessedAt,
            MethodologyVersion = model.MethodologyVersion,
            PublicScore = model.PublicScore,
            FinalScore = model.FinalScore,
            VotesCount = model.VotesCount,
        };
}