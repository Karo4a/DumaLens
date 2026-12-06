using DumaLens.Entities.ValidationConstants;
using DumaLens.Services.Contracts.Models;
using FluentValidation;

namespace DumaLens.Services.Workspace;

/// <summary>
/// Валидатор установки экспертной важности (ФТ-50)
/// </summary>
public class SetImportanceModelValidator : AbstractValidator<SetImportanceModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public SetImportanceModelValidator()
    {
        RuleFor(x => x.Score)
            .InclusiveBetween(ImportanceValidationConstants.ScoreMin, ImportanceValidationConstants.ScoreMax)
            .WithMessage($"Экспертная оценка должна быть в диапазоне от {ImportanceValidationConstants.ScoreMin} до {ImportanceValidationConstants.ScoreMax}");
        RuleFor(x => x.Score)
            .Must(score => score % ImportanceValidationConstants.ScoreStep == 0m)
            .WithMessage($"Экспертная оценка ставится с шагом {ImportanceValidationConstants.ScoreStep}");
        RuleFor(x => x.Justification)
            .NotEmpty()
            .WithMessage("Обоснование экспертной оценки обязательно")
            .MaximumLength(ImportanceValidationConstants.JustificationMaxLength)
            .WithMessage($"Длина обоснования не должна превышать {ImportanceValidationConstants.JustificationMaxLength} символов");
        RuleFor(x => x.MethodologyVersion)
            .NotEmpty()
            .WithMessage("Версия методики обязательна")
            .MaximumLength(ImportanceValidationConstants.MethodVersionMaxLength)
            .WithMessage($"Длина версии методики не должна превышать {ImportanceValidationConstants.MethodVersionMaxLength} символов");
    }
}

/// <summary>
/// Валидатор создания сохранённого запроса
/// </summary>
public class CreateSavedQueryModelValidator : AbstractValidator<CreateSavedQueryModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public CreateSavedQueryModelValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Название запроса обязательно")
            .MaximumLength(WorkspaceValidationConstants.NameMaxLength)
            .WithMessage($"Длина названия не должна превышать {WorkspaceValidationConstants.NameMaxLength} символов");
        RuleFor(x => x.QueryString)
            .NotEmpty()
            .WithMessage("Строка запроса обязательна")
            .MaximumLength(WorkspaceValidationConstants.QueryStringMaxLength)
            .WithMessage($"Длина строки запроса не должна превышать {WorkspaceValidationConstants.QueryStringMaxLength} символов")
            .Must(SavedQueryUrl.IsSearchUrl)
            .WithMessage("Строка запроса должна быть относительной ссылкой на /search");
    }
}

/// <summary>
/// Валидатор изменения сохранённого запроса
/// </summary>
public class UpdateSavedQueryModelValidator : AbstractValidator<UpdateSavedQueryModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public UpdateSavedQueryModelValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Название запроса обязательно")
            .MaximumLength(WorkspaceValidationConstants.NameMaxLength)
            .WithMessage($"Длина названия не должна превышать {WorkspaceValidationConstants.NameMaxLength} символов");
        RuleFor(x => x.QueryString)
            .NotEmpty()
            .WithMessage("Строка запроса обязательна")
            .MaximumLength(WorkspaceValidationConstants.QueryStringMaxLength)
            .WithMessage($"Длина строки запроса не должна превышать {WorkspaceValidationConstants.QueryStringMaxLength} символов")
            .Must(SavedQueryUrl.IsSearchUrl)
            .WithMessage("Строка запроса должна быть относительной ссылкой на /search");
    }
}

/// <summary>
/// Валидатор создания личной коллекции
/// </summary>
public class CreateCollectionModelValidator : AbstractValidator<CreateCollectionModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public CreateCollectionModelValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Название коллекции обязательно")
            .MaximumLength(WorkspaceValidationConstants.NameMaxLength)
            .WithMessage($"Длина названия не должна превышать {WorkspaceValidationConstants.NameMaxLength} символов");
        RuleFor(x => x.Description)
            .MaximumLength(WorkspaceValidationConstants.DescriptionMaxLength)
            .When(x => x.Description != null)
            .WithMessage($"Длина описания не должна превышать {WorkspaceValidationConstants.DescriptionMaxLength} символов");
    }
}

/// <summary>
/// Валидатор изменения личной коллекции
/// </summary>
public class UpdateCollectionModelValidator : AbstractValidator<UpdateCollectionModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public UpdateCollectionModelValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty()
            .WithMessage("Название коллекции обязательно")
            .MaximumLength(WorkspaceValidationConstants.NameMaxLength)
            .WithMessage($"Длина названия не должна превышать {WorkspaceValidationConstants.NameMaxLength} символов");
        RuleFor(x => x.Description)
            .MaximumLength(WorkspaceValidationConstants.DescriptionMaxLength)
            .When(x => x.Description != null)
            .WithMessage($"Длина описания не должна превышать {WorkspaceValidationConstants.DescriptionMaxLength} символов");
    }
}

/// <summary>
/// Валидатор добавления элемента в коллекцию
/// </summary>
public class AddCollectionItemModelValidator : AbstractValidator<AddCollectionItemModel>
{
    /// <summary>
    /// Конструктор
    /// </summary>
    public AddCollectionItemModelValidator()
    {
        RuleFor(x => x.ItemType)
            .Must(type => CollectionTokens.Parse(type) != null)
            .WithMessage("Тип элемента должен быть vote или bill");
        RuleFor(x => x.ItemKey)
            .NotEmpty()
            .WithMessage("Ключ элемента обязателен")
            .MaximumLength(WorkspaceValidationConstants.ItemKeyMaxLength)
            .WithMessage($"Длина ключа элемента не должна превышать {WorkspaceValidationConstants.ItemKeyMaxLength} символов");
    }
}

/// <summary>
/// Проверка сохранённой строки запроса: допускается только относительная ссылка на /search
/// </summary>
internal static class SavedQueryUrl
{
    private const string SearchPath = "/search";

    /// <summary>
    /// Ссылка на /search без параметров или с параметрами поиска; внешние адреса и нормализуемые
    /// браузером варианты (двойной слэш, обратный слэш) не допускаются
    /// </summary>
    public static bool IsSearchUrl(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || !value.StartsWith(SearchPath, StringComparison.Ordinal))
        {
            return false;
        }
        if (value.Length > SearchPath.Length && value[SearchPath.Length] != '?')
        {
            return false;
        }
        foreach (var symbol in value)
        {
            if (symbol == '\\' || char.IsControl(symbol) || char.IsWhiteSpace(symbol))
            {
                return false;
            }
        }
        return true;
    }
}