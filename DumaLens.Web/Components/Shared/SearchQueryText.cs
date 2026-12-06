using DumaLens.Api.Client;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DumaLens.Web.Components.Shared;

/// <summary>
/// Человекочитаемое описание условий поиска по канонической строке запроса (/search?…)
/// </summary>
public static class SearchQueryText
{
    private static readonly Regex ConditionKey = new(@"^factionConditions\[(\d+)\]\.(faction|result|operator|threshold|basis)$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    /// <summary>
    /// Описание условий запроса; строка без фильтров даёт «все голосования без фильтров»
    /// </summary>
    /// <param name="queryString">Каноническая строка запроса (URL страницы поиска или только строка параметров)</param>
    /// <param name="legalBranchTitles">Подписи отраслей законодательства по коду</param>
    /// <param name="thematicBlockTitles">Названия тематических блоков по идентификатору</param>
    /// <param name="tagTitles">Названия редакционных тегов по slug</param>
    /// <param name="factionTitles">Названия фракций по коду</param>
    public static string Describe(
        string? queryString,
        IReadOnlyDictionary<string, string>? legalBranchTitles = null,
        IReadOnlyDictionary<int, string>? thematicBlockTitles = null,
        IReadOnlyDictionary<string, string>? tagTitles = null,
        IReadOnlyDictionary<string, string>? factionTitles = null)
    {
        var query = Parse(queryString);
        var parts = new List<string>();

        var text = Get(query, "q");
        if (!string.IsNullOrWhiteSpace(text))
        {
            parts.Add($"запрос «{text.Trim()}»");
        }

        if (int.TryParse(Get(query, "convocation"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var convocation) && convocation > 0)
        {
            parts.Add("созыв " + convocation.ToString(CultureInfo.InvariantCulture));
        }

        var dateFrom = Get(query, "dateFrom");
        var dateTo = Get(query, "dateTo");
        if (!string.IsNullOrWhiteSpace(dateFrom) || !string.IsNullOrWhiteSpace(dateTo))
        {
            parts.Add($"период {(string.IsNullOrWhiteSpace(dateFrom) ? "…" : dateFrom)} — {(string.IsNullOrWhiteSpace(dateTo) ? "…" : dateTo)}");
        }

        var billNumber = Get(query, "billNumber");
        if (!string.IsNullOrWhiteSpace(billNumber))
        {
            parts.Add("законопроект № " + billNumber.Trim());
        }

        var stage = Get(query, "stage");
        if (!string.IsNullOrWhiteSpace(stage))
        {
            parts.Add("стадия: " + StageText(stage));
        }

        var outcome = Get(query, "outcome");
        if (!string.IsNullOrWhiteSpace(outcome))
        {
            parts.Add("итог: " + OutcomeText(outcome));
        }

        var legalBranch = Get(query, "legalBranch");
        if (!string.IsNullOrWhiteSpace(legalBranch))
        {
            parts.Add("отрасль: " + Label(legalBranchTitles, legalBranch.Trim()));
        }

        if (int.TryParse(Get(query, "thematicBlock"), NumberStyles.Integer, CultureInfo.InvariantCulture, out var thematicBlock) && thematicBlock > 0)
        {
            parts.Add("тематический блок: " + Label(thematicBlockTitles, thematicBlock));
        }

        var tags = ReadTags(query);
        if (tags.Count > 0)
        {
            var titles = tags.Select(slug => Label(tagTitles, slug));
            parts.Add("теги: " + string.Join(", ", titles) + (IsAllTags(query) ? " (все)" : string.Empty));
        }

        var aspect = Get(query, "tagAspect");
        if (tags.Count > 0 && !string.IsNullOrWhiteSpace(aspect))
        {
            parts.Add("аспект тегов: " + AspectText(aspect));
        }

        foreach (var condition in ReadConditions(query))
        {
            parts.Add("условие: " + ConditionText(condition, factionTitles));
        }

        if (string.Equals(Get(query, "summary"), "legalBranch", StringComparison.OrdinalIgnoreCase))
        {
            parts.Add("сводка по разделам отрасли");
        }

        var minImportance = Get(query, "minExpertImportance");
        if (!string.IsNullOrWhiteSpace(minImportance))
        {
            parts.Add("важность от " + minImportance.Trim());
        }

        if (parts.Count == 0)
        {
            return "все голосования без фильтров";
        }

        parts.Add("сортировка: " + SortText(Get(query, "sort")));
        return string.Join(" · ", parts);
    }

    private static Dictionary<string, StringValues> Parse(string? queryString)
    {
        var text = (queryString ?? string.Empty).Trim();
        var index = text.IndexOf('?', StringComparison.Ordinal);
        var queryText = index >= 0 ? text[index..] : text;
        if (queryText.Length == 0)
        {
            return new Dictionary<string, StringValues>(StringComparer.OrdinalIgnoreCase);
        }

        if (queryText[0] != '?')
        {
            queryText = "?" + queryText;
        }

        return new Dictionary<string, StringValues>(QueryHelpers.ParseQuery(queryText), StringComparer.OrdinalIgnoreCase);
    }

    private static string Get(Dictionary<string, StringValues> query, string key)
        => query.TryGetValue(key, out var value) ? value.ToString() : string.Empty;

    private static bool IsAllTags(Dictionary<string, StringValues> query)
        => string.Equals(Get(query, "tagsMode"), "all", StringComparison.OrdinalIgnoreCase);

    private static List<string> ReadTags(Dictionary<string, StringValues> query)
        => query.TryGetValue("tags", out var values)
            ? values
                .Where(slug => !string.IsNullOrWhiteSpace(slug))
                .Select(slug => slug!.Trim())
                .Distinct(StringComparer.Ordinal)
                .ToList()
            : [];

    /// <summary>
    /// Фракционные условия из строки запроса (индексы в исходном порядке)
    /// </summary>
    private static List<FactionConditionUi> ReadConditions(Dictionary<string, StringValues> query)
    {
        var parsed = new Dictionary<int, FactionConditionUi>();
        foreach (var pair in query)
        {
            var match = ConditionKey.Match(pair.Key);
            if (!match.Success
                || !int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
            {
                continue;
            }

            if (!parsed.TryGetValue(index, out var condition))
            {
                condition = new FactionConditionUi();
                parsed[index] = condition;
            }

            var value = pair.Value.ToString();
            switch (match.Groups[2].Value.ToLowerInvariant())
            {
                case "faction":
                    condition.Faction = value;
                    break;
                case "result":
                    condition.Result = value;
                    break;
                case "operator":
                    condition.Operator = value;
                    break;
                case "threshold" when double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var threshold):
                    condition.Threshold = threshold;
                    break;
                case "basis":
                    condition.Basis = value;
                    break;
            }
        }

        return parsed.OrderBy(pair => pair.Key).Select(pair => pair.Value).ToList();
    }

    private static string ConditionText(FactionConditionUi condition, IReadOnlyDictionary<string, string>? factionTitles)
    {
        var threshold = condition.Threshold.ToString("0.#", CultureInfo.InvariantCulture);
        var basis = condition.Basis == "voted" ? "от голосовавших" : "от состава";
        return $"{Label(factionTitles, condition.Faction)} {ResultText(condition.Result)} {OperatorText(condition.Operator)} {threshold}% {basis}";
    }

    private static string Label(IReadOnlyDictionary<string, string>? titles, string key)
        => titles != null && titles.TryGetValue(key, out var title) && !string.IsNullOrWhiteSpace(title) ? title : key;

    private static string Label(IReadOnlyDictionary<int, string>? titles, int key)
        => titles != null && titles.TryGetValue(key, out var title) && !string.IsNullOrWhiteSpace(title)
            ? title
            : key.ToString(CultureInfo.InvariantCulture);

    private static string StageText(string value)
        => Enum.TryParse<VoteStage>(value, out var parsed) ? UiFormat.StageLabel(parsed) : value;

    private static string OutcomeText(string value)
        => value switch
        {
            "accepted" => "Принят",
            "rejected" => "Отклонён",
            "unknown" => "Неизвестно",
            _ => value,
        };

    private static string AspectText(string value)
        => value switch
        {
            "instrument" => "инструмент",
            "subject" => "предмет",
            "direction" => "направление",
            _ => value,
        };

    private static string ResultText(string value)
        => value switch
        {
            "accept" => "за",
            "decline" => "против",
            "abstain" => "воздержались",
            "none" => "не голосовали",
            _ => value,
        };

    private static string OperatorText(string value)
        => value switch
        {
            "gte" => "≥",
            "lte" => "≤",
            _ => value,
        };

    private static string SortText(string value)
        => value switch
        {
            "dateAsc" => "по дате ↑",
            "relevance" => "по релевантности",
            "acceptCountDesc" => "по числу «за» ↓",
            "importanceDesc" => "по экспертной важности ↓",
            _ => "по дате ↓",
        };
}