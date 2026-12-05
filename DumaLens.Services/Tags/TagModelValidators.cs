using DumaLens.Entities.Contracts.Enums;
using DumaLens.Entities.ValidationConstants;
using DumaLens.Services.Contracts.Models;
using FluentValidation;
using System.Text.RegularExpressions;

namespace DumaLens.Services.Tags;

/// <summary>
/// Валидатор создания тега
/// </summary>
public partial class CreateTagModelValidator : AbstractValidator<CreateTagModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public CreateTagModelValidator()
    {
        RuleFor(x => x.Slug)
            .NotEmpty()
            .WithMessage("Машинное имя тега обязательно")
            .MaximumLength(TagValidationConstants.SlugMaxLength)
            .Matches(SlugRegex())
            .WithMessage("Машинное имя тега должно состоять из строчной латиницы, цифр и дефисов");

        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Название тега обязательно")
            .MaximumLength(TagValidationConstants.TitleMaxLength);

        RuleFor(x => x.Aspect)
            .Must(aspect => Enum.TryParse<TagAspect>(aspect, ignoreCase: true, out var parsed)
                && !int.TryParse(aspect, out _)
                && parsed != TagAspect.Assessment)
            .WithMessage("Аспект должен быть instrument, subject или direction (assessment зарезервирован)");

        RuleFor(x => x.Description)
            .MaximumLength(TagValidationConstants.DescriptionMaxLength)
            .When(x => x.Description != null);
    }

    private static Regex SlugRegex() => new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.None, TimeSpan.FromMilliseconds(50));
}

/// <summary>
/// Валидатор изменения тега
/// </summary>
public class UpdateTagModelValidator : AbstractValidator<UpdateTagModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public UpdateTagModelValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty()
            .WithMessage("Название тега обязательно")
            .MaximumLength(TagValidationConstants.TitleMaxLength);
        RuleFor(x => x.Description)
            .MaximumLength(TagValidationConstants.DescriptionMaxLength)
            .When(x => x.Description != null);
    }
}

/// <summary>
/// Валидатор объединения тегов
/// </summary>
public class TagMergeModelValidator : AbstractValidator<TagMergeModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public TagMergeModelValidator()
    {
        RuleFor(x => x.TargetId)
            .NotEmpty()
            .WithMessage("Целевой тег обязателен");
        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Причина объединения обязательна")
            .MaximumLength(TagValidationConstants.ReasonMaxLength);
    }
}

/// <summary>
/// Валидатор архивации тега
/// </summary>
public class TagArchiveModelValidator : AbstractValidator<TagArchiveModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public TagArchiveModelValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Причина архивации обязательна")
            .MaximumLength(TagValidationConstants.ReasonMaxLength);
    }
}

/// <summary>
/// Валидатор восстановления архивного тега
/// </summary>
public class TagRestoreModelValidator : AbstractValidator<TagRestoreModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public TagRestoreModelValidator()
    {
        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Причина восстановления обязательна")
            .MaximumLength(TagValidationConstants.ReasonMaxLength);
    }
}

/// <summary>
/// Валидатор запроса очереди модерации
/// </summary>
public class TagQueueQueryModelValidator : AbstractValidator<TagQueueQueryModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public TagQueueQueryModelValidator()
    {
        RuleFor(x => x.EntityType)
            .Must(type => string.Equals(type, "bill", StringComparison.OrdinalIgnoreCase)
                || string.Equals(type, "vote", StringComparison.OrdinalIgnoreCase))
            .When(x => !string.IsNullOrWhiteSpace(x.EntityType))
            .WithMessage("Тип объекта должен быть bill или vote");
        RuleFor(x => x.Source)
            .Must(source => TagTokens.ParseBindingSource(source) != null)
            .When(x => !string.IsNullOrWhiteSpace(x.Source))
            .WithMessage("Источник привязки должен быть manual или auto_keyword");
        RuleFor(x => x.MinConfidence)
            .InclusiveBetween(0m, 1m)
            .When(x => x.MinConfidence.HasValue)
            .WithMessage("Порог уверенности — от 0 до 1");
    }
}

/// <summary>
/// Валидатор решения по привязке в очереди
/// </summary>
public class TagBindingDecisionModelValidator : AbstractValidator<TagBindingDecisionModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public TagBindingDecisionModelValidator()
    {
        RuleFor(x => x.EntityType)
            .Must(type => string.Equals(type, "bill", StringComparison.OrdinalIgnoreCase)
                || string.Equals(type, "vote", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Тип объекта должен быть bill или vote");
        RuleFor(x => x.EntityId)
            .NotEmpty()
            .WithMessage("Объект привязки обязателен");
        RuleFor(x => x.TagId)
            .NotEmpty()
            .WithMessage("Тег обязателен");
        RuleFor(x => x.Reason)
            .MaximumLength(TagValidationConstants.ReasonMaxLength)
            .When(x => x.Reason != null);
    }
}

/// <summary>
/// Валидатор ручной привязки тега
/// </summary>
public partial class ManualTagModelValidator : AbstractValidator<ManualTagModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public ManualTagModelValidator()
    {
        RuleFor(x => x.Slug)
            .NotEmpty()
            .WithMessage("Машинное имя тега обязательно")
            .Matches(SlugRegex())
            .WithMessage("Машинное имя тега должно состоять из строчной латиницы, цифр и дефисов");
        RuleFor(x => x.Justification)
            .MaximumLength(TagValidationConstants.JustificationMaxLength)
            .When(x => x.Justification != null);
    }

    private static Regex SlugRegex() => new("^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.None, TimeSpan.FromMilliseconds(50));
}

/// <summary>
/// Валидатор создания правила автотегирования
/// </summary>
public class CreateTagRuleModelValidator : AbstractValidator<CreateTagRuleModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public CreateTagRuleModelValidator()
    {
        RuleFor(x => x.TagSlug)
            .NotEmpty()
            .WithMessage("Машинное имя тега обязательно");
        RuleFor(x => x.Pattern)
            .NotEmpty()
            .WithMessage("Шаблон правила обязателен")
            .MaximumLength(TagValidationConstants.PatternMaxLength)
            .Must(pattern => TagRuleRegex.IsValid(pattern, out _))
            .WithMessage("Шаблон правила не компилируется");
        RuleFor(x => x.Field)
            .Must(field => string.Equals(field?.Trim(), "Title", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Поле правила должно быть Title");

        RuleFor(x => x.ExcludePattern)
            .MaximumLength(TagValidationConstants.PatternMaxLength)
            .Must(pattern => TagRuleRegex.IsValid(pattern, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.ExcludePattern))
            .WithMessage("Шаблон исключения не компилируется");
        RuleFor(x => x.ContextWindow)
            .InclusiveBetween(0, TagValidationConstants.ContextWindowMax)
            .WithMessage($"Ширина контекстного окна — от 0 до {TagValidationConstants.ContextWindowMax}");
        RuleFor(x => x.Weight)
            .InclusiveBetween(0m, 1m)
            .WithMessage("Вес правила — от 0 до 1");
        RuleFor(x => x.ContextStems)
            .Must(stems => stems == null || stems.Count <= TagValidationConstants.ContextStemsMax)
            .WithMessage($"Основ контекста — не больше {TagValidationConstants.ContextStemsMax}");
        RuleForEach(x => x.ContextStems)
            .MaximumLength(TagValidationConstants.ContextStemMaxLength)
            .When(x => x.ContextStems != null);
    }
}

/// <summary>
/// Валидатор изменения правила автотегирования
/// </summary>
public class UpdateTagRuleModelValidator : AbstractValidator<UpdateTagRuleModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public UpdateTagRuleModelValidator()
    {
        RuleFor(x => x.Pattern)
            .NotEmpty()
            .WithMessage("Шаблон правила обязателен")
            .MaximumLength(TagValidationConstants.PatternMaxLength)
            .Must(pattern => TagRuleRegex.IsValid(pattern, out _))
            .WithMessage("Шаблон правила не компилируется");
        RuleFor(x => x.Field)
            .Must(field => string.Equals(field?.Trim(), "Title", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Поле правила должно быть Title");

        RuleFor(x => x.ExcludePattern)
            .MaximumLength(TagValidationConstants.PatternMaxLength)
            .Must(pattern => TagRuleRegex.IsValid(pattern, out _))
            .When(x => !string.IsNullOrWhiteSpace(x.ExcludePattern))
            .WithMessage("Шаблон исключения не компилируется");
        RuleFor(x => x.ContextWindow)
            .InclusiveBetween(0, TagValidationConstants.ContextWindowMax)
            .WithMessage($"Ширина контекстного окна — от 0 до {TagValidationConstants.ContextWindowMax}");
        RuleFor(x => x.Weight)
            .InclusiveBetween(0m, 1m)
            .WithMessage("Вес правила — от 0 до 1");
        RuleFor(x => x.ContextStems)
            .Must(stems => stems == null || stems.Count <= TagValidationConstants.ContextStemsMax)
            .WithMessage($"Основ контекста — не больше {TagValidationConstants.ContextStemsMax}");
        RuleForEach(x => x.ContextStems)
            .MaximumLength(TagValidationConstants.ContextStemMaxLength)
            .When(x => x.ContextStems != null);
    }
}

/// <summary>
/// Валидатор запуска применения правил
/// </summary>
public class ApplyTagRulesModelValidator : AbstractValidator<ApplyTagRulesModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public ApplyTagRulesModelValidator()
    {
        RuleFor(x => x.MaxBills)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Ограничение числа законопроектов не может быть отрицательным");
        RuleFor(x => x.MinConfidence)
            .InclusiveBetween(0m, 1m)
            .WithMessage("Порог уверенности — от 0 до 1");
    }
}

/// <summary>
/// Валидатор исправления нормализации
/// </summary>
public class ApplyCorrectionModelValidator : AbstractValidator<ApplyCorrectionModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public ApplyCorrectionModelValidator()
    {
        RuleFor(x => x.SiteId)
            .GreaterThan(0)
            .WithMessage("Идентификатор голосования должен быть положительным");
        RuleFor(x => x.Field)
            .Must(field => string.Equals(field, TagValidationConstants.CorrectionFieldStage, StringComparison.OrdinalIgnoreCase)
                || string.Equals(field, TagValidationConstants.CorrectionFieldBill, StringComparison.OrdinalIgnoreCase)
                || string.Equals(field, TagValidationConstants.CorrectionFieldTitle, StringComparison.OrdinalIgnoreCase))
            .WithMessage("Поле исправления должно быть stage, bill или title");
        RuleFor(x => x.Value)
            .NotNull()
            .WithMessage("Значение исправления обязательно (пустая строка допустима только для номера законопроекта)")
            .MaximumLength(TagValidationConstants.CorrectionValueMaxLength);
        RuleFor(x => x.Field)
            .NotNull()
            .WithMessage("Поле исправления обязательно");
        RuleFor(x => x.Reason)
            .NotEmpty()
            .WithMessage("Причина исправления обязательна")
            .MaximumLength(TagValidationConstants.ReasonMaxLength);
    }
}