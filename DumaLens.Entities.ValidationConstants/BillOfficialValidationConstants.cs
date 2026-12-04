namespace DumaLens.Entities.ValidationConstants;

/// <summary>
/// Константы официальных признаков СОЗД (отрасль законодательства, тематический блок, атрибуты)
/// </summary>
public static class BillOfficialValidationConstants
{
    /// <summary>
    /// Длина кода классификатора правовых актов (180.020.040)
    /// </summary>
    public const int ClassifierCodeLength = 11;

    /// <summary>
    /// Длина кода верхнего раздела классификатора (первые три цифры)
    /// </summary>
    public const int TopCodeLength = 3;

    /// <summary>
    /// Максимальная длина названия отрасли или раздела классификатора
    /// </summary>
    public const int BranchLabelMaxLength = 512;

    /// <summary>
    /// Максимальная длина названия тематического блока
    /// </summary>
    public const int TopicNameMaxLength = 256;

    /// <summary>
    /// Максимальная длина формы законопроекта
    /// </summary>
    public const int FormMaxLength = 128;

    /// <summary>
    /// Максимальная длина названия комитета (строка целиком, включая запятые)
    /// </summary>
    public const int CommitteeMaxLength = 512;

    /// <summary>
    /// Максимальная длина записи о принадлежности к примерной программе
    /// </summary>
    public const int ProgramMembershipMaxLength = 256;

    /// <summary>
    /// Максимальная длина источника официального признака
    /// </summary>
    public const int SourceMaxLength = 64;

    /// <summary>
    /// Максимальная длина версии классификатора
    /// </summary>
    public const int VersionMaxLength = 64;

    /// <summary>
    /// Минимальный идентификатор тематического блока (справочник API Госдумы, 62698–62703)
    /// </summary>
    public const int TopicIdMin = 62698;

    /// <summary>
    /// Максимальный идентификатор тематического блока (справочник API Госдумы, 62698–62703)
    /// </summary>
    public const int TopicIdMax = 62703;
}