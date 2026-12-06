using DumaLens.Entities.ValidationConstants;

namespace DumaLens.Api.Models.Bills;

/// <summary>
/// Установка или пересмотр экспертной оценки законопроекта
/// </summary>
public class SetImportanceRequestApiModel
{
    /// <summary>
    /// Экспертная оценка (0–10, шаг 0,5)
    /// </summary>
    public decimal Score { get; set; }

    /// <summary>
    /// Обоснование оценки (обязательно)
    /// </summary>
    public string Justification { get; set; } = string.Empty;

    /// <summary>
    /// Версия методики оценки
    /// </summary>
    public string MethodologyVersion { get; set; } = ImportanceValidationConstants.DefaultMethodVersion;
}