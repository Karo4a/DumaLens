using DumaLens.Entities.ValidationConstants;
using DumaLens.Repositories.Contracts.Models;
using System.Text.RegularExpressions;

namespace DumaLens.Services.Tags;

/// <summary>
/// Совпадение правила с заголовком
/// </summary>
/// <param name="RuleId">Идентификатор правила</param>
/// <param name="TagId">Идентификатор тега</param>
/// <param name="TagSlug">Машинное имя тега</param>
/// <param name="Pattern">Шаблон правила</param>
/// <param name="Fragment">Совпавший фрагмент заголовка</param>
/// <param name="Weight">Вес правила</param>
/// <param name="IsFocus">Совпадение относится к заголовку с фокус-частью «(в части …)»</param>
public sealed record TagRuleHit(
    Guid RuleId,
    Guid TagId,
    string TagSlug,
    string Pattern,
    string Fragment,
    decimal Weight,
    bool IsFocus);

/// <summary>
/// Сопоставление заголовка с набором правил: якорь → исключение → контекстное окно
/// </summary>
/// <remarks>
/// Порядок условий повторяет смысл правила: исключение отменяет правило целиком (слово
/// стоит в названии чужого закона или это квалификатор), контекст отменяет только
/// конкретное совпадение. Контекст ищется в окне <see cref="TagRule.ContextWindow"/>
/// слов слева и справа от совпадения.
/// </remarks>
public sealed class TagRuleMatcher
{
    private static readonly Regex Word = new(
        @"[А-Яа-яЁё\-]+",
        RegexOptions.CultureInvariant | RegexOptions.Compiled | RegexOptions.IgnoreCase,
        TimeSpan.FromMilliseconds(250));

    private readonly IReadOnlyList<CompiledRule> rules;
    private readonly bool needsContext;

    /// <summary>
    /// Конструктор
    /// </summary>
    /// <param name="rules">Правила (включённые, активных тегов)</param>
    public TagRuleMatcher(IReadOnlyCollection<TagRuleDbModel> rules)
    {
        this.rules = rules.Select(rule => new CompiledRule(
                rule,
                TagRuleRegex.Compile(rule.Pattern),
                string.IsNullOrWhiteSpace(rule.ExcludePattern) ? null : TagRuleRegex.Compile(rule.ExcludePattern),
                rule.ContextStems is { Length: > 0 } ? rule.ContextStems : null))
            .ToList();
        needsContext = this.rules.Any(rule => rule.Context is { Length: > 0 });
    }

    /// <summary>
    /// Находит все совпадения правил в нормализованном заголовке
    /// </summary>
    /// <param name="title">Нормализованный заголовок</param>
    /// <returns>Совпадения по всем сработавшим правилам</returns>
    public IReadOnlyList<TagRuleHit> Match(string title)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return [];
        }

        var tokens = needsContext ? Tokenize(title) : [];
        var focus = title.Contains("(в части", StringComparison.OrdinalIgnoreCase);
        var hits = new List<TagRuleHit>();
        foreach (var rule in rules)
        {
            if (rule.Exclude is not null && rule.Exclude.IsMatch(title))
            {
                continue;
            }

            for (var match = rule.Anchor.Match(title); match.Success; match = match.NextMatch())
            {
                if (rule.Context is { Length: > 0 } context
                    && !HasContext(tokens, match.Index, match.Index + match.Length, context, rule.Window))
                {
                    continue;
                }

                hits.Add(new TagRuleHit(
                    rule.Rule.Id,
                    rule.Rule.TagId,
                    rule.Rule.TagSlug,
                    rule.Rule.Pattern,
                    match.Value.Trim(),
                    rule.Rule.Weight,
                    focus));
                break;
            }
        }

        return hits;
    }

    private static List<Token> Tokenize(string title)
    {
        var tokens = new List<Token>();
        foreach (Match match in Word.Matches(title))
        {
            tokens.Add(new Token(match.Value.ToLowerInvariant(), match.Index, match.Index + match.Length));
        }

        return tokens;
    }

    private static bool HasContext(
        IReadOnlyList<Token> tokens,
        int hitStart,
        int hitEnd,
        IReadOnlyList<string> stems,
        int window)
    {
        var first = IndexOfToken(tokens, hitStart, hitEnd, fromEnd: false);
        var last = IndexOfToken(tokens, hitStart, hitEnd, fromEnd: true);
        if (first < 0 || last < 0)
        {
            return false;
        }

        var from = Math.Max(0, first - window);
        var to = Math.Min(tokens.Count, last + window + 1);
        for (var index = from; index < to; index++)
        {
            foreach (var stem in stems)
            {
                if (tokens[index].Value.StartsWith(stem, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static int IndexOfToken(IReadOnlyList<Token> tokens, int hitStart, int hitEnd, bool fromEnd)
    {
        for (var index = 0; index < tokens.Count; index++)
        {
            var token = tokens[index];
            var inside = fromEnd
                ? token.Start < hitEnd && token.End >= hitEnd
                : token.Start <= hitStart && token.End > hitStart;
            if (inside)
            {
                return index;
            }
        }

        return -1;
    }

    private sealed record Token(string Value, int Start, int End);

    private sealed record CompiledRule(
        TagRuleDbModel Rule,
        Regex Anchor,
        Regex? Exclude,
        string[]? Context)
    {
        public int Window => Rule.ContextWindow > 0 ? Rule.ContextWindow : TagValidationConstants.ContextWindowDefault;
    }
}