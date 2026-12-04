namespace DumaLens.Entities.Contracts;

/// <summary>
/// Тематические блоки законопроектов — справочник шести значений API Госдумы (62698–62703)
/// </summary>
/// <remarks>
/// Идентификаторы и названия взяты из справочника тематических блоков API Госдумы;
/// они не совпадают с кодами классификатора правовых актов. В карточке СОЗД название
/// приходит строкой — идентификатор определяется по точному совпадению названия.
/// </remarks>
public static class ThematicBlocksDefault
{
    /// <summary>
    /// Источник официального признака
    /// </summary>
    public const string Source = "СОЗД";

    /// <summary>
    /// Шесть тематических блоков: идентификатор API и название
    /// </summary>
    public static readonly IReadOnlyList<(int Id, string Name)> All =
    [
        (62698, "Государственное строительство и конституционные права граждан"),
        (62699, "Экономическая политика"),
        (62700, "Социальная политика"),
        (62701, "Бюджетное, налоговое, финансовое законодательство"),
        (62702, "Оборона и безопасность"),
        (62703, "Ратификация международных договоров Российской Федерации"),
    ];

    /// <summary>
    /// Определяет идентификатор тематического блока по названию из карточки
    /// </summary>
    /// <param name="name">Название тематического блока</param>
    /// <returns>Идентификатор или null, если название не распознано</returns>
    public static int? FindId(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }
        foreach (var block in All)
        {
            if (string.Equals(block.Name, name.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                return block.Id;
            }
        }
        return null;
    }
}