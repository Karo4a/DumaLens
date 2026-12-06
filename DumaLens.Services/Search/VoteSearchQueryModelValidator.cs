using DumaLens.Entities.Contracts.Enums;
using DumaLens.Entities.ValidationConstants;
using DumaLens.Repositories.Contracts.Enums;
using DumaLens.Services.Contracts.Models;
using FluentValidation;
using System.Text.RegularExpressions;

namespace DumaLens.Services.Search;

/// <summary>
/// Валидатор запроса поиска голосований (ФТ-20–ФТ-24, контракт 04-functionality.md §3)
/// </summary>
public partial class VoteSearchQueryModelValidator : AbstractValidator<VoteSearchQueryModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public VoteSearchQueryModelValidator()
    {
        RuleFor(x => x.Query)
            .MaximumLength(VoteSearchValidationConstants.QueryMaxLength)
            .When(x => x.Query != null)
            .WithMessage($"Длина текстового запроса не должна превышать {VoteSearchValidationConstants.QueryMaxLength} символов");

        RuleFor(x => x.Convocation)
            .InclusiveBetween(VoteSearchValidationConstants.ConvocationNumberMin, VoteSearchValidationConstants.ConvocationNumberMax)
            .When(x => x.Convocation.HasValue)
            .WithMessage($"Номер созыва должен быть в диапазоне от {VoteSearchValidationConstants.ConvocationNumberMin} до {VoteSearchValidationConstants.ConvocationNumberMax}");

        RuleFor(x => x.BillNumber)
            .MaximumLength(BillValidationConstants.NumberMaxLength)
            .When(x => x.BillNumber != null)
            .WithMessage($"Длина номера законопроекта не должна превышать {BillValidationConstants.NumberMaxLength} символов");

        RuleFor(x => x.LegalBranch)
            .Must(code => LegalBranchCodeRegex().IsMatch((code ?? string.Empty).Trim()))
            .When(x => !string.IsNullOrEmpty(x.LegalBranch))
            .WithMessage("Код отрасли законодательства должен иметь вид 030.000.000");

        RuleFor(x => x.ThematicBlock)
            .InclusiveBetween(BillOfficialValidationConstants.TopicIdMin, BillOfficialValidationConstants.TopicIdMax)
            .When(x => x.ThematicBlock.HasValue)
            .WithMessage($"Идентификатор тематического блока должен быть в диапазоне от {BillOfficialValidationConstants.TopicIdMin} до {BillOfficialValidationConstants.TopicIdMax}");

        RuleFor(x => x.Tags)
            .NotNull()
            .WithMessage("Список тегов не может быть null");

        RuleFor(x => x.Tags)
            .Must(tags => tags.Count <= TagValidationConstants.TagsFilterMax)
            .When(x => x.Tags != null)
            .WithMessage($"Число тегов в фильтре не должно превышать {TagValidationConstants.TagsFilterMax}");

        RuleForEach(x => x.Tags)
            .Must(slug => !string.IsNullOrWhiteSpace(slug) && TagSlugRegex().IsMatch(slug.Trim()))
            .WithMessage("Машинное имя тега должно состоять из строчной латиницы, цифр и дефисов");

        RuleFor(x => x.TagsMode)
            .Must(mode => string.Equals(mode, SearchTokenParser.TagsModeAll, StringComparison.OrdinalIgnoreCase)
                || string.Equals(mode, "any", StringComparison.OrdinalIgnoreCase))
            .When(x => x.TagsMode != null)
            .WithMessage("Неизвестный режим тегов. Допустимо: all, any");

        RuleFor(x => x.TagAspect)
            .Must(aspect => SearchTokenParser.ParseTagAspect(aspect) is { } parsed && parsed != TagAspect.Assessment)
            .When(x => x.TagAspect != null)
            .WithMessage("Неизвестный аспект тега. Допустимы: instrument, subject, direction (assessment зарезервирован)");

        RuleFor(x => x.TagAspect)
            .Must((query, _) => query.Tags.Count > 0)
            .When(x => x.TagAspect != null)
            .WithMessage("Аспект тегов применяется только вместе с фильтром по тегам");

        RuleFor(x => x.Summary)
            .Must(summary => string.Equals(summary, VoteSearchService.LegalBranchSummaryToken, StringComparison.OrdinalIgnoreCase))
            .When(x => x.Summary != null)
            .WithMessage("Неизвестная сводка. Допустимо: legalBranch");

        RuleFor(x => x.MinExpertImportance)
            .InclusiveBetween(ImportanceValidationConstants.ScoreMin, ImportanceValidationConstants.ScoreMax)
            .When(x => x.MinExpertImportance.HasValue)
            .WithMessage($"Минимальная экспертная важность должна быть в диапазоне от {ImportanceValidationConstants.ScoreMin} до {ImportanceValidationConstants.ScoreMax}");

        RuleFor(x => x.Stage)
            .Must(stage => SearchTokenParser.ParseStage(stage) != null)
            .When(x => x.Stage != null)
            .WithMessage((x, stage) => $"Неизвестная стадия голосования: «{stage}». Допустимы: FirstReading, SecondReading, SecondReadingAcceptedAmendments, SecondReadingRejectedAmendments, ThirdReading, AsBasis, AsWhole, Reject, ReturnToSecondReading, Procedural, Unknown");

        RuleFor(x => x.Outcome)
            .Must(outcome => SearchTokenParser.ParseOutcome(outcome) != null)
            .When(x => x.Outcome != null)
            .WithMessage((x, outcome) => $"Неизвестный исход голосования: «{outcome}». Допустимы: Accepted, Rejected, Unknown");

        RuleFor(x => x.Sort)
            .Must(sort => SearchTokenParser.ParseSort(sort) != null)
            .When(x => x.Sort != null)
            .WithMessage((x, sort) => $"Неизвестная сортировка: «{sort}». Допустимы: dateDesc, dateAsc, relevance, acceptCountDesc, importanceDesc");

        RuleFor(x => x.Sort)
            .Must((query, sort) => SearchTokenParser.ParseSort(sort) != VoteSearchSort.Relevance || !string.IsNullOrWhiteSpace(query.Query))
            .WithMessage("Сортировка по релевантности доступна только с текстовым запросом");

        RuleFor(x => x.DateFrom)
            .LessThanOrEqualTo(x => x.DateTo)
            .When(x => x.DateFrom.HasValue && x.DateTo.HasValue)
            .WithMessage("dateFrom не может быть позже dateTo");

        RuleFor(x => x.Page)
            .InclusiveBetween(VoteSearchValidationConstants.PageMin, VoteSearchValidationConstants.PageMax)
            .WithMessage($"Номер страницы должен быть в диапазоне от {VoteSearchValidationConstants.PageMin} до {VoteSearchValidationConstants.PageMax}");

        RuleFor(x => x.PageSize)
            .InclusiveBetween(VoteSearchValidationConstants.PageSizeMin, VoteSearchValidationConstants.PageSizeMax)
            .WithMessage($"Размер страницы должен быть в диапазоне от {VoteSearchValidationConstants.PageSizeMin} до {VoteSearchValidationConstants.PageSizeMax}");

        RuleFor(x => x.FactionConditions)
            .NotNull()
            .WithMessage("Список фракционных условий не может быть null");

        RuleFor(x => x.FactionConditions)
            .Must(conditions => conditions.Count <= VoteSearchValidationConstants.FactionConditionsMax)
            .When(x => x.FactionConditions != null)
            .WithMessage($"Число фракционных условий не должно превышать {VoteSearchValidationConstants.FactionConditionsMax}");

        RuleForEach(x => x.FactionConditions)
            .SetValidator(new FactionConditionQueryModelValidator());
    }

    /// <summary>
    /// Формат кода классификатора правовых актов: три группы по три цифры
    /// </summary>
    [GeneratedRegex(@"^\d{3}\.\d{3}\.\d{3}$")]
    private static partial Regex LegalBranchCodeRegex();

    /// <summary>
    /// Формат машинного имени тега: строчная латиница, цифры и дефисы
    /// </summary>
    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)*$")]
    private static partial Regex TagSlugRegex();
}

/// <summary>
/// Валидатор фракционного условия поиска
/// </summary>
public class FactionConditionQueryModelValidator : AbstractValidator<FactionConditionQueryModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public FactionConditionQueryModelValidator()
    {
        RuleFor(x => x.Faction)
            .NotEmpty()
            .WithMessage("Фракция обязательна")
            .MaximumLength(CommonValidationConstants.TitleMaxLength)
            .WithMessage($"Длина названия фракции не должна превышать {CommonValidationConstants.TitleMaxLength} символов");

        RuleFor(x => x.Result)
            .Must(result => SearchTokenParser.ParseResult(result) != null)
            .WithMessage((x, result) => $"Неизвестный результат фракции: «{result}». Допустимы: accept, decline, abstain, none");

        RuleFor(x => x.Operator)
            .Must(operatorToken => SearchTokenParser.ParseOperator(operatorToken) != null)
            .WithMessage((x, operatorToken) => $"Неизвестный оператор сравнения: «{operatorToken}». Допустимы: gte, lte");

        RuleFor(x => x.Threshold)
            .InclusiveBetween(CommonValidationConstants.PercentMin, CommonValidationConstants.PercentMax)
            .WithMessage($"Порог должен быть в диапазоне от {CommonValidationConstants.PercentMin} до {CommonValidationConstants.PercentMax}");

        RuleFor(x => x.Basis)
            .Must(basis => SearchTokenParser.ParseBasis(basis) != null)
            .WithMessage((x, basis) => $"Неизвестная база процента: «{basis}». Допустимы: members, voted");

        RuleFor(x => x.Basis)
            .Must((condition, basis) => !(SearchTokenParser.ParseResult(condition.Result) == VoteResult.None && SearchTokenParser.ParseBasis(basis) == PercentBasis.Voted))
            .WithMessage("База «проголосовавшие» (voted) недоступна для результата «не голосовал» (none)");
    }
}