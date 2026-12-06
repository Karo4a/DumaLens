using DumaLens.Entities.ValidationConstants;

namespace DumaLens.Services.Contracts;

/// <summary>
/// Настройки экспорта (секция конфигурации «Export», 17-roles-design.md §7.3)
/// </summary>
public class ExportOptions
{
    /// <summary>
    /// Имя секции конфигурации
    /// </summary>
    public const string SectionName = "Export";

    /// <summary>
    /// Лимит строк одного экспорта (по умолчанию 10 000)
    /// </summary>
    public int MaxRows { get; set; } = WorkspaceValidationConstants.ExportMaxRowsDefault;
}