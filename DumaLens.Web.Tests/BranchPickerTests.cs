using Bunit;
using DumaLens.Api.Client;
using DumaLens.Web.Components.Shared;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Web;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Выбор отрасли законодательства: разделы свёрнуты по умолчанию, поиск и стрелки их раскрывают
/// </summary>
public class BranchPickerTests : TestContext
{
    /// <summary>
    /// JS-интероп в пикере — улучшения (выделение текста, прокрутка), без них выбор работает
    /// </summary>
    public BranchPickerTests()
    {
        JSInterop.Mode = JSRuntimeMode.Loose;
    }

    /// <summary>
    /// При открытии раскрыт только первый раздел: 1169 пунктов разом не рисуются
    /// </summary>
    [Fact]
    public void OpenShouldRenderOnlyFirstSection()
    {
        var cut = RenderComponent<BranchPicker>(parameters => parameters.Add(component => component.Codes, Catalog()));

        cut.FindAll(".bp-input").First().Click();

        cut.FindAll(".bp-group").Should().HaveCount(2);
        cut.FindAll(".bp-item").Should().HaveCount(2, "раскрыт только первый раздел");
    }

    /// <summary>
    /// Клик по заголовку раздела раскрывает его пункты
    /// </summary>
    [Fact]
    public void ClickingSectionHeaderShouldExpandIt()
    {
        var cut = RenderComponent<BranchPicker>(parameters => parameters.Add(component => component.Codes, Catalog()));
        cut.FindAll(".bp-input").First().Click();

        cut.FindAll(".bp-group").ElementAt(1).Click();

        cut.FindAll(".bp-item").Should().HaveCount(4);
    }

    /// <summary>
    /// Поиск игнорирует свёрнутость: совпадения из закрытых разделов всё равно видны
    /// </summary>
    [Fact]
    public void SearchShouldFindItemsInCollapsedSections()
    {
        var cut = RenderComponent<BranchPicker>(parameters => parameters.Add(component => component.Codes, Catalog()));
        cut.FindAll(".bp-input").First().Click();

        cut.FindAll(".bp-input").First().Input("жилище");

        cut.FindAll(".bp-item").Should().ContainSingle().Which.TextContent.Should().Contain("Жилище");
    }

    /// <summary>
    /// Стрелка вниз на последнем пункте раскрывает следующий раздел и переходит в него
    /// </summary>
    [Fact]
    public void ArrowDownAtLastItemShouldExpandNextSection()
    {
        var cut = RenderComponent<BranchPicker>(parameters => parameters.Add(component => component.Codes, Catalog()));
        var input = cut.FindAll(".bp-input").First();
        input.Click();

        input.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });
        input.KeyDown(new KeyboardEventArgs { Key = "ArrowDown" });

        cut.FindAll(".bp-item").Should().HaveCount(4, "свёрнутый раздел раскрывается со стрелки");
    }

    private static IReadOnlyList<ClassifierSectionApiModel> Catalog() =>
    [
        new() { Code = "010.000.000", Title = "Конституционный строй", Level = 1 },
        new() { Code = "010.010.000", Title = "Права и свободы", Level = 2, ParentCode = "010.000.000" },
        new() { Code = "030.000.000", Title = "Гражданское право", Level = 1 },
        new() { Code = "030.030.000", Title = "Жилище", Level = 2, ParentCode = "030.000.000" },
    ];
}