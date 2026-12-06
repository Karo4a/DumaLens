namespace DumaLens.Entities.ValidationConstants;

/// <summary>
/// Константы экспертной важности законопроекта (Э12, 17-roles-design.md §6)
/// </summary>
public static class ImportanceValidationConstants
{
    /// <summary>
    /// Минимальная экспертная оценка
    /// </summary>
    public const decimal ScoreMin = 0m;

    /// <summary>
    /// Максимальная экспертная оценка
    /// </summary>
    public const decimal ScoreMax = 10m;

    /// <summary>
    /// Шаг шкалы экспертной оценки
    /// </summary>
    public const decimal ScoreStep = 0.5m;

    /// <summary>
    /// Максимальная длина обоснования экспертной оценки
    /// </summary>
    public const int JustificationMaxLength = 2000;

    /// <summary>
    /// Максимальная длина версии методики оценки
    /// </summary>
    public const int MethodVersionMaxLength = 64;

    /// <summary>
    /// Версия методики по умолчанию
    /// </summary>
    public const string DefaultMethodVersion = "expert-v1";

    /// <summary>
    /// Код действия аудита: установка или пересмотр экспертной оценки
    /// </summary>
    public const string AuditImportanceSet = "importance.set";

    /// <summary>
    /// Тип объекта аудита: экспертная важность законопроекта
    /// </summary>
    public const string EntityBillImportance = "billImportance";
}