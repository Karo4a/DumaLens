using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Services.Tags;

/// <summary>
/// Строковые токены редакционного слоя в контракте API
/// </summary>
/// <remarks>
/// Имена перечислений C# — PascalCase, контракт API — строчные токены; источник привязки
/// дополнительно использует подчёркивание (auto_keyword). Один словарь токенов на все
/// преобразования исключает расхождение слоёв.
/// </remarks>
public static class TagTokens
{
    /// <summary>
    /// Токен аспекта: instrument, subject, direction, assessment
    /// </summary>
    public static string Aspect(TagAspect aspect)
        => aspect switch
        {
            TagAspect.Instrument => "instrument",
            TagAspect.Subject => "subject",
            TagAspect.Direction => "direction",
            TagAspect.Assessment => "assessment",
            _ => aspect.ToString().ToLowerInvariant(),
        };

    /// <summary>
    /// Токен статуса тега: active, merged, archived
    /// </summary>
    public static string Status(TagStatus status)
        => status switch
        {
            TagStatus.Active => "active",
            TagStatus.Merged => "merged",
            TagStatus.Archived => "archived",
            _ => status.ToString().ToLowerInvariant(),
        };

    /// <summary>
    /// Токен источника привязки: manual, auto_keyword
    /// </summary>
    public static string BindingSource(TagBindingSource source)
        => source switch
        {
            TagBindingSource.Manual => "manual",
            TagBindingSource.AutoKeyword => "auto_keyword",
            _ => source.ToString().ToLowerInvariant(),
        };

    /// <summary>
    /// Разбирает токен источника привязки (manual, auto_keyword); null — без фильтра
    /// </summary>
    public static TagBindingSource? ParseBindingSource(string? value)
        => value?.Trim().ToLowerInvariant() switch
        {
            "manual" => TagBindingSource.Manual,
            "auto_keyword" => TagBindingSource.AutoKeyword,
            _ => null,
        };

    /// <summary>
    /// Токен статуса исправления: applied, reverted
    /// </summary>
    public static string CorrectionStatusToken(CorrectionStatus status)
        => status switch
        {
            CorrectionStatus.Applied => "applied",
            CorrectionStatus.Reverted => "reverted",
            _ => status.ToString().ToLowerInvariant(),
        };
}