using DumaLens.Entities.ValidationConstants;
using System.Text.Json;

namespace DumaLens.Services.Tags;

/// <summary>
/// Снимки ключевых полей объектов редакционного слоя для журнала аудита
/// </summary>
internal static class AuditSnapshot
{
    private static readonly JsonSerializerOptions Options = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    /// <summary>
    /// Сериализует снимок в JSON
    /// </summary>
    internal static string ToJson(object? value)
        => value == null ? "null" : JsonSerializer.Serialize(value, Options);

    /// <summary>
    /// Ограничивает длину снимка размером колонки
    /// </summary>
    internal static string? Truncate(string? value)
        => value is null || value.Length <= TagValidationConstants.SnapshotMaxLength
            ? value
            : value[..TagValidationConstants.SnapshotMaxLength];
}