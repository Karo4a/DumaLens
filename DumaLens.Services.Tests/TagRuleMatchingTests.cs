using DumaLens.Entities.ValidationConstants;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Services.Tags;
using FluentAssertions;
using Xunit;

namespace DumaLens.Services.Tests;

/// <summary>
/// Тесты нормализации заголовка, сопоставления правил и оценки уверенности
/// </summary>
public class TagRuleMatchingTests
{
    /// <summary>
    /// Технический префикс голосования (чтение, таблица поправок) отсекается
    /// </summary>
    [Fact]
    public void NormalizeShouldStripTechnicalPrefix()
    {
        var title = "(2 чтение таб. 2 цифровые поправки, поправка № 114) О проекте федерального закона № 1000006-7 \"О внесении изменений\"";

        var normalized = TitleNormalizer.Normalize(title);

        normalized.Should().StartWith("О проекте");
        normalized.Should().NotContain("цифровые поправки");
    }

    /// <summary>
    /// Хвост о принятии в первом чтении с устаревшим названием отсекается
    /// </summary>
    [Fact]
    public void NormalizeShouldStripAdoptedTail()
    {
        var title = "О проекте федерального закона № 1 \"О налогах\" (принят в 1 чтении с наименованием \"О сборах\")";

        var normalized = TitleNormalizer.Normalize(title);

        normalized.Should().Be("О проекте федерального закона № 1 \"О налогах\"");
    }

    /// <summary>
    /// Процедурные постановления распознаются и исключаются до сопоставления
    /// </summary>
    /// <param name="title">Заголовок</param>
    /// <param name="expected">Ожидаемый результат</param>
    [Theory]
    [InlineData("О составе Комитета Государственной Думы по природным ресурсам", true)]
    [InlineData("Об информации Министра природных ресурсов", true)]
    [InlineData("О внесении изменения в статью 7 Федерального закона \"Об охране окружающей среды\"", false)]
    public void IsProceduralShouldDetectAdministrativeActs(string title, bool expected)
        => TitleNormalizer.IsProcedural(title).Should().Be(expected);

    /// <summary>
    /// Исключение отменяет правило целиком
    /// </summary>
    [Fact]
    public void MatcherShouldApplyExclude()
    {
        var matcher = new TagRuleMatcher([
            Rule("liability-relaxation", "смягч", exclude: "смягч[а-яё]*\\s+(?:ограничени|требовани)"),
        ]);

        matcher.Match("О смягчении ограничений при закупках").Should().BeEmpty();
        matcher.Match("О смягчении административной ответственности").Should().ContainSingle();
    }

    /// <summary>
    /// Контекстное окно требует предметное слово рядом с якорем
    /// </summary>
    [Fact]
    public void MatcherShouldRequireContext()
    {
        var matcher = new TagRuleMatcher([
            Rule("ecology", "природн", context: ["ресурс", "территори"], window: 3),
        ]);

        matcher.Match("Об охране природных ресурсов").Should().ContainSingle();
        matcher.Match("О добыче природного газа").Should().BeEmpty("контекстного слова рядом нет");
    }

    /// <summary>
    /// Попадание в фокус-часть «(в части …)» помечается
    /// </summary>
    [Fact]
    public void MatcherShouldMarkFocus()
    {
        var matcher = new TagRuleMatcher([Rule("taxes", "налог")]);

        var hit = matcher.Match("О внесении изменений в Налоговый кодекс (в части налога на прибыль)").Should().ContainSingle().Subject;

        hit.IsFocus.Should().BeTrue();
        hit.Fragment.Should().Be("Налог", "фрагмент сохраняет исходный регистр заголовка");
    }

    /// <summary>
    /// Уверенность растёт от числа правил тега и попадания в фокус-часть
    /// </summary>
    [Fact]
    public void ConfidenceShouldGrowWithIndependentEvidence()
    {
        TagConfidence.Compute([1.0m], false).Should().Be(0.70m);
        TagConfidence.Compute([1.0m], true).Should().Be(0.85m);
        TagConfidence.Compute([1.0m, 1.0m], false).Should().Be(0.90m);
        TagConfidence.Compute([1.0m, 1.0m, 1.0m], true).Should().Be(1.0m);
        TagConfidence.Compute([0.8m], false).Should().Be(0.56m);
        TagConfidence.Compute([], false).Should().Be(0m);
    }

    /// <summary>
    /// Вес масштабирует базу только своего правила, прибавка за независимое правило от веса не зависит
    /// </summary>
    [Fact]
    public void ConfidenceShouldNotScaleExtraRuleBonusByMaxWeight()
    {
        TagConfidence.Compute([0.5m, 0.5m], false).Should().Be(0.55m, "два правила выше порога 0,5 не должны схлопываться до 0,45");
        TagConfidence.Compute([0.9m, 1.0m], false).Should().Be(0.90m);
        TagConfidence.Compute([0.6m, 0.8m], false).Should().Be(0.76m);
    }

    /// <summary>
    /// Правило без контекста применяется к любому заголовку
    /// </summary>
    [Fact]
    public void MatcherShouldAcceptRuleWithoutConditions()
    {
        var matcher = new TagRuleMatcher([Rule("fines", "штраф")]);

        matcher.Match("О внесении изменений в Кодекс об административных правонарушениях").Should().BeEmpty();
        matcher.Match("Об увеличении штрафов").Should().ContainSingle();
    }

    /// <summary>
    /// Вес правила не влияет на факт совпадения, только на уверенность
    /// </summary>
    [Fact]
    public void WeightShouldNotAffectMatching()
    {
        var matcher = new TagRuleMatcher([Rule("taxes", "сбор", weight: 0.8m)]);

        var hit = matcher.Match("О таможенных сборах").Should().ContainSingle().Subject;

        hit.Weight.Should().Be(0.8m);
        hit.TagSlug.Should().Be("taxes");
    }

    /// <summary>
    /// Правило только с якорем и без исключения не падает на пустом шаблоне
    /// </summary>
    [Fact]
    public void MatcherShouldIgnoreEmptyTitle()
        => new TagRuleMatcher([Rule("fines", "штраф")]).Match(string.Empty).Should().BeEmpty();

    private static TagRuleDbModel Rule(
        string slug,
        string pattern,
        string? exclude = null,
        string[]? context = null,
        int window = 0,
        decimal weight = 1.0m)
        => new()
        {
            Id = Guid.NewGuid(),
            TagId = Guid.NewGuid(),
            TagSlug = slug,
            TagTitle = slug,
            Pattern = pattern,
            ExcludePattern = exclude,
            ContextStems = context,
            ContextWindow = window,
            Weight = weight,
            Field = TagRulesDefaultField,
            Enabled = true,
            MethodVersion = TagValidationConstants.MethodVersion,
        };

    private const string TagRulesDefaultField = "Title";
}