using DumaLens.Api.Client;
using DumaLens.Web.Components.Shared;
using FluentAssertions;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Построение и фильтрация списка отраслей законодательства для выбора с поиском
/// </summary>
public class BranchOptionsTests
{
    private static IReadOnlyList<ClassifierSectionApiModel> Catalog() =>
    [
        new() { Code = "010.000.000", Title = "Конституционный строй", Level = 1 },
        new() { Code = "010.010.000", Title = "Конституция", Level = 2, ParentCode = "010.000.000" },
        new() { Code = "010.010.010", Title = "Права и свободы", Level = 3, ParentCode = "010.010.000" },
        new() { Code = "030.000.000", Title = "Гражданское право", Level = 1 },
        new() { Code = "030.030.000", Title = "Юридические лица", Level = 2, ParentCode = "030.000.000" },
        new() { Code = "210.040.000", Title = "Подраздел без раздела", Level = 2, ParentCode = "210.000.000" },
    ];

    [Fact]
    public void Build_GroupsBySectionAndAddsSyntheticRootForOrphan()
    {
        var groups = BranchOptions.Build(Catalog(), string.Empty);

        groups.Should().HaveCount(3);
        groups[0].Title.Should().Be("Конституционный строй");
        groups[0].Items.Select(item => item.Code).Should().ContainInOrder("010.000.000", "010.010.000", "010.010.010");
        var orphan = groups[2];
        orphan.Items[0].Code.Should().Be("210.000.000");
        orphan.Items[0].Title.Should().Contain("вне справочника");
        orphan.Items.Should().Contain(item => item.Code == "210.040.000");
    }

    [Fact]
    public void Build_UnknownValue_AddsCurrentFilterGroup()
    {
        var groups = BranchOptions.Build(Catalog(), "999.000.000");

        groups[0].Title.Should().Be("Текущий фильтр");
        groups[0].Items.Single().Code.Should().Be("999.000.000");
    }

    [Fact]
    public void FilterGroups_MatchesCodeAndTitleCaseInsensitive()
    {
        var groups = BranchOptions.Build(Catalog(), string.Empty);

        BranchOptions.FilterGroups(groups, "ЮРИДИЧЕСКИЕ").Should().ContainSingle()
            .Which.Items.Should().ContainSingle().Which.Code.Should().Be("030.030.000");
        BranchOptions.FilterGroups(groups, "030.03").Should().ContainSingle()
            .Which.Items.Should().ContainSingle().Which.Code.Should().Be("030.030.000", "поиск идёт по подстроке кода");
        BranchOptions.FilterGroups(groups, "жилище").Should().BeEmpty();
        BranchOptions.FilterGroups(groups, "  ").Should().HaveCount(3, "пустой запрос возвращает весь список");
    }

    [Fact]
    public void FilterGroups_MatchesFullCaptionWithDashAndExtraWords()
    {
        var groups = BranchOptions.Build(Catalog(), string.Empty);

        // Подпись выбранного значения целиком: «код — название» не должна ломать поиск
        BranchOptions.FilterGroups(groups, "010.010.010 — Права и свободы").Should().ContainSingle()
            .Which.Items.Should().ContainSingle().Which.Code.Should().Be("010.010.010");
        // Частичная правка с другим тире и лишним словом
        BranchOptions.FilterGroups(groups, "010.010 - Права").Should().ContainSingle()
            .Which.Items.Should().ContainSingle().Which.Code.Should().Be("010.010.010");
        // Пробелы и регистр не важны
        BranchOptions.FilterGroups(groups, "  ПРАВА   свободы ").Should().ContainSingle()
            .Which.Items.Should().ContainSingle().Which.Code.Should().Be("010.010.010");
    }

    [Fact]
    public void Display_ReturnsCodeWithTitle_OrRawCode()
    {
        var groups = BranchOptions.Build(Catalog(), string.Empty);

        BranchOptions.Display(groups, "030.030.000").Should().Be("030.030.000 — Юридические лица");
        BranchOptions.Display(groups, "999.000.000").Should().Be("999.000.000");
        BranchOptions.Display(groups, string.Empty).Should().BeEmpty();
    }
}