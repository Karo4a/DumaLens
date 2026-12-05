using DumaLens.Api.Client;

namespace DumaLens.Web.Components.Shared;

/// <summary>
/// Пункт списка отраслей законодательства
/// </summary>
/// <param name="Code">Код классификатора (например, 030.030.000)</param>
/// <param name="Title">Название пункта</param>
/// <param name="Level">Уровень кода: 1 — раздел, 2 — подраздел, 3 — третий уровень</param>
public sealed record BranchOption(string Code, string Title, int Level);

/// <summary>
/// Группа пунктов: раздел классификатора и его подразделы
/// </summary>
/// <param name="Title">Название раздела</param>
/// <param name="Items">Пункты раздела, включая сам раздел</param>
public sealed record BranchGroup(string Title, IReadOnlyList<BranchOption> Items);

/// <summary>
/// Построение и фильтрация списка отраслей законодательства для выбора с поиском
/// </summary>
public static class BranchOptions
{
    /// <summary>
    /// Разделитель кода и названия в подписи выбранного значения
    /// </summary>
    public const string CaptionSeparator = " — ";

    /// <summary>
    /// Группирует коды по разделам верхнего уровня
    /// </summary>
    /// <param name="codes">Все коды классификатора</param>
    /// <param name="value">Текущее значение фильтра (может отсутствовать в справочнике)</param>
    /// <remarks>
    /// Коды без раздела верхнего уровня (источник иногда отдаёт подраздел без родителя) получают
    /// синтетический раздел «вне справочника», чтобы фильтр по всему семейству оставался выбираемым.
    /// Текущее значение, которого нет в справочнике вовсе, показывается отдельной группой.
    /// </remarks>
    public static IReadOnlyList<BranchGroup> Build(IReadOnlyList<ClassifierSectionApiModel> codes, string value)
    {
        var groups = new List<BranchGroup>();
        var byPrefix = codes
            .GroupBy(item => item.Code.Length >= 3 ? item.Code[..3] : item.Code, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToList(), StringComparer.Ordinal);
        var roots = codes
            .Where(item => item.Level == 1 && item.Code.Length >= 3)
            .OrderBy(item => item.Code, StringComparer.Ordinal)
            .ToList();
        var covered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var root in roots)
        {
            var items = byPrefix[root.Code[..3]]
                .OrderBy(item => item.Code, StringComparer.Ordinal)
                .Select(item => new BranchOption(item.Code, item.Title, item.Level))
                .ToList();
            covered.UnionWith(items.Select(item => item.Code));
            groups.Add(new BranchGroup(root.Title, items));
        }
        var rootPrefixes = roots.Select(root => root.Code[..3]).ToHashSet(StringComparer.Ordinal);
        foreach (var prefix in byPrefix.Keys.Where(item => !rootPrefixes.Contains(item)).OrderBy(item => item, StringComparer.Ordinal))
        {
            var items = byPrefix[prefix]
                .OrderBy(item => item.Code, StringComparer.Ordinal)
                .Select(item => new BranchOption(item.Code, item.Title, item.Level))
                .ToList();
            var synthetic = new BranchOption(prefix + ".000.000", $"Раздел {prefix} (вне справочника)", 1);
            items.Insert(0, synthetic);
            covered.UnionWith(items.Select(item => item.Code));
            groups.Add(new BranchGroup(synthetic.Title, items));
        }
        if (!string.IsNullOrWhiteSpace(value) && !covered.Contains(value))
        {
            groups.Insert(0, new BranchGroup("Текущий фильтр", [new BranchOption(value, "код вне справочника", 1)]));
        }
        return groups;
    }

    /// <summary>
    /// Подпись выбранного значения: код и название (пустая строка — фильтр не задан)
    /// </summary>
    /// <param name="groups">Группы, построенные <see cref="Build"/></param>
    /// <param name="value">Текущее значение фильтра</param>
    public static string Display(IReadOnlyList<BranchGroup> groups, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }
        var option = groups.SelectMany(group => group.Items).FirstOrDefault(item => item.Code == value);
        return option == null ? value : option.Code + CaptionSeparator + option.Title;
    }

    /// <summary>
    /// Оставляет группы и пункты, в которых код или название содержат подстроку
    /// </summary>
    /// <param name="groups">Группы, построенные <see cref="Build"/></param>
    /// <param name="query">Поисковая подстрока (пустая — все пункты)</param>
    public static IReadOnlyList<BranchGroup> FilterGroups(IReadOnlyList<BranchGroup> groups, string query)
    {
        var needle = query.Trim();
        if (needle.Length == 0)
        {
            return groups;
        }
        // Подпись выбранного значения содержит «код — название»: ищем по словам и не считаем тире частью запроса
        var tokens = needle
            .Replace(CaptionSeparator, " ", StringComparison.Ordinal)
            .Replace('—', ' ')
            .Replace('–', ' ')
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(token => token.Any(char.IsLetterOrDigit))
            .ToArray();
        var filtered = new List<BranchGroup>();
        foreach (var group in groups)
        {
            var items = group.Items
                .Where(item => tokens.All(token =>
                    item.Code.Contains(token, StringComparison.OrdinalIgnoreCase)
                    || item.Title.Contains(token, StringComparison.OrdinalIgnoreCase)))
                .ToList();
            if (items.Count > 0)
            {
                filtered.Add(new BranchGroup(group.Title, items));
            }
        }
        return filtered;
    }
}