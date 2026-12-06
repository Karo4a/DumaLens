using DumaLens.Web.Components.Shared;
using FluentAssertions;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Человекочитаемая сводка условий поиска (Э12: сохранённые запросы)
/// </summary>
public class SearchQueryTextTests
{
    /// <summary>
    /// Пустая строка запроса — поиск без фильтров
    /// </summary>
    [Fact]
    public void EmptyQuery_DescribesUnfilteredSearch()
    {
        SearchQueryText.Describe(null).Should().Be("все голосования без фильтров");
        SearchQueryText.Describe("/search").Should().Be("все голосования без фильтров");
    }

    /// <summary>
    /// Текст, созыв и сортировка читаются словами
    /// </summary>
    [Fact]
    public void TextAndConvocation_AreHumanReadable()
    {
        var text = SearchQueryText.Describe("/search?q=%D0%B0%D0%BB%D0%BA%D0%BE%D0%B3%D0%BE%D0%BB%D1%8C&convocation=8&sort=dateAsc");

        text.Should().Contain("запрос «алкоголь»");
        text.Should().Contain("созыв 8");
        text.Should().Contain("сортировка: по дате ↑");
    }

    /// <summary>
    /// Фракционные условия разбираются в связные фразы, проценты и база процента
    /// </summary>
    [Fact]
    public void FactionConditions_AreDescribed()
    {
        var url = "/search?factionConditions%5B0%5D.faction=ER&factionConditions%5B0%5D.result=accept"
            + "&factionConditions%5B0%5D.operator=gte&factionConditions%5B0%5D.threshold=90&factionConditions%5B0%5D.basis=members"
            + "&factionConditions%5B1%5D.faction=KPRF&factionConditions%5B1%5D.result=decline"
            + "&factionConditions%5B1%5D.operator=lte&factionConditions%5B1%5D.threshold=10&factionConditions%5B1%5D.basis=voted";

        var text = SearchQueryText.Describe(
            url,
            factionTitles: new Dictionary<string, string> { ["ER"] = "Единая Россия", ["KPRF"] = "КПРФ" });

        text.Should().Contain("условие: Единая Россия за ≥ 90% от состава");
        text.Should().Contain("условие: КПРФ против ≤ 10% от голосовавших");
    }

    /// <summary>
    /// Теги, отрасль, тематический блок и важность подставляются подписями справочников
    /// </summary>
    [Fact]
    public void TagsAndClassifiers_UseTitles()
    {
        var text = SearchQueryText.Describe(
            "/search?tags=fines&tags=migration&tagsMode=all&tagAspect=subject&legalBranch=090.000.000&thematicBlock=62699&minExpertImportance=7",
            new Dictionary<string, string> { ["090.000.000"] = "090.000.000 — Хозяйственная деятельность" },
            new Dictionary<int, string> { [62699] = "Экономическая политика" },
            new Dictionary<string, string> { ["fines"] = "Штрафы", ["migration"] = "Миграция" });

        text.Should().Contain("отрасль: 090.000.000 — Хозяйственная деятельность");
        text.Should().Contain("тематический блок: Экономическая политика");
        text.Should().Contain("теги: Штрафы, Миграция (все)");
        text.Should().Contain("аспект тегов: предмет");
        text.Should().Contain("важность от 7");
    }

    /// <summary>
    /// Мусор в строке запроса не роняет описание: неизвестные ключи игнорируются
    /// </summary>
    [Fact]
    public void UnknownParameters_AreIgnored()
    {
        SearchQueryText.Describe("/search?foo=bar&convocation=abc").Should().Be("все голосования без фильтров");
    }
}