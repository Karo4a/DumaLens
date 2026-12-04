using AngleSharp;
using AngleSharp.Dom;
using DumaLens.Parsing.Contracts;
using DumaLens.Parsing.Contracts.Models;
using System.Text.RegularExpressions;

namespace DumaLens.Parsing;

/// <summary>
/// Парсер паспортной таблицы карточки законопроекта СОЗД (официальные признаки, Э11.0)
/// </summary>
/// <remarks>
/// Строка паспортной таблицы — <c>span.opch_l_txt</c> (подпись) и <c>div.opch_r</c> (значение)
/// в одном <c>tr</c>. «Отрасль законодательства» может содержать несколько значений через запятую
/// и полный путь по иерархии; деление — по позиции следующего кода вне скобок, а не по запятой:
/// в названиях отраслей и комитетов запятые встречаются, а «(см. также …)» — часть названия.
/// Комитеты сохраняются строкой целиком.
/// </remarks>
public sealed partial class SozdBillParser : ISozdBillParser
{
    private const string LegalBranchKey = "Отрасль законодательства";
    private const string ThematicBlockKey = "Тематический блок законопроектов";
    private const string FormKey = "Форма законопроекта";
    private const string ResponsibleCommitteeKey = "Ответственный комитет";
    private const string ProfileCommitteeKey = "Профильный комитет";
    private const string ProgramMembershipKey = "Принадлежность к примерной программе";

    /// <inheritdoc/>
    public ParsedBillCard Parse(string html)
    {
        var context = BrowsingContext.New(Configuration.Default);
        var document = context.OpenAsync(request => request.Content(html)).GetAwaiter().GetResult();

        var card = new ParsedBillCard();
        var branches = new List<ParsedLegalBranch>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (var labelElement in document.QuerySelectorAll("span.opch_l_txt"))
        {
            var key = HtmlText.Clean(labelElement.TextContent);
            if (key.Length == 0)
            {
                continue;
            }

            var valueElement = FindPassportRow(labelElement)?.QuerySelector("div.opch_r");
            var value = HtmlText.Clean(valueElement?.TextContent);
            if (value.Length == 0)
            {
                continue;
            }

            switch (key)
            {
                case LegalBranchKey:
                    AddLegalBranches(value, branches, seen);
                    break;
                case ThematicBlockKey:
                    card.ThematicBlockName ??= value;
                    break;
                case FormKey:
                    card.Form ??= value;
                    break;
                case ResponsibleCommitteeKey:
                    card.ResponsibleCommittee ??= value;
                    break;
                case ProfileCommitteeKey:
                    card.ProfileCommittee ??= value;
                    break;
                case ProgramMembershipKey:
                    card.ProgramMembership ??= value;
                    break;
            }
        }

        card.LegalBranches = branches;
        return card;
    }

    /// <summary>
    /// Делит значение отрасли на отдельные записи (код + название или только текст) без деления по запятой
    /// </summary>
    private static void AddLegalBranches(string value, List<ParsedLegalBranch> branches, HashSet<string> seen)
    {
        foreach (var part in SplitBranches(value))
        {
            var item = part.Trim().Trim(',', ';').Trim();
            if (item.Length == 0)
            {
                continue;
            }

            var match = BranchCodeRegex().Match(item);
            var branch = match.Success
                ? new ParsedLegalBranch
                {
                    Code = match.Groups["code"].Value,
                    RawLabel = HtmlText.Clean(match.Groups["label"].Value),
                    TopCode = match.Groups["code"].Value[..3],
                }
                : new ParsedLegalBranch
                {
                    Code = null,
                    RawLabel = item,
                    TopCode = null,
                };

            if (branch.RawLabel.Length == 0)
            {
                branch.RawLabel = item;
            }

            var dedupKey = branch.Code ?? branch.RawLabel;
            if (seen.Add(dedupKey))
            {
                branches.Add(branch);
            }
        }
    }

    /// <summary>
    /// Находит строку паспортной таблицы (ближайший предок tr) для подписи
    /// </summary>
    private static IElement? FindPassportRow(IElement element)
    {
        var current = element.ParentElement;
        while (current is not null)
        {
            if (string.Equals(current.TagName, "TR", StringComparison.OrdinalIgnoreCase))
            {
                return current;
            }
            current = current.ParentElement;
        }
        return null;
    }

    /// <summary>
    /// Делит значение отрасли по позиции следующего кода вне скобок
    /// </summary>
    /// <remarks>
    /// Перечисление «(см. также 030.150.020, …)» — часть названия отрасли, а не отдельные отрасли:
    /// деление внутри скобок порождает строки с меткой «)» и голыми кодами и ломает данные карточки.
    /// </remarks>
    private static List<string> SplitBranches(string value)
    {
        var parts = new List<string>();
        var start = 0;
        foreach (Match match in CodeSearchRegex().Matches(value))
        {
            if (InParentheses(value, match.Index))
            {
                continue;
            }
            var separator = match.Index - 1;
            while (separator >= 0 && (value[separator] == ',' || value[separator] == ';' || char.IsWhiteSpace(value[separator])))
            {
                separator--;
            }
            if (separator == match.Index - 1)
            {
                continue;
            }
            parts.Add(value[start..(separator + 1)]);
            start = match.Index;
        }
        parts.Add(value[start..]);
        return parts;
    }

    /// <summary>
    /// Находится ли позиция внутри скобок
    /// </summary>
    private static bool InParentheses(string value, int index)
    {
        var depth = 0;
        for (var i = 0; i < index; i++)
        {
            if (value[i] == '(')
            {
                depth++;
            }
            else if (value[i] == ')')
            {
                depth = Math.Max(0, depth - 1);
            }
        }
        return depth > 0;
    }

    [GeneratedRegex(@"\d{3}\.\d{3}\.\d{3}\b")]
    private static partial Regex CodeSearchRegex();

    [GeneratedRegex(@"^(?<code>\d{3}\.\d{3}\.\d{3})[\s,;]*(?<label>.*)$")]
    private static partial Regex BranchCodeRegex();
}