using Bunit;
using Bunit.TestDoubles;
using DumaLens.Api.Client;
using DumaLens.Web.Components.Layout;
using DumaLens.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Шапка: разделы по ролям, группа справочников, иконка темы и кнопка бургер-панели
/// </summary>
public class NavMenuTests : TestContext
{
    /// <summary>
    /// Аноним видит справочники и вход, но не личные и не ролевые разделы
    /// </summary>
    [Fact]
    public void Anonymous_SeesCatalogAndLogin()
    {
        var markup = Render().Markup;

        markup.Should().Contain("Справочники");
        markup.Should().Contain("Войти");
        markup.Should().NotContain("Мои исследования");
        markup.Should().NotContain("Модерация");
        markup.Should().NotContain("Администрирование");
    }

    /// <summary>
    /// Пользователь видит «Мои исследования», но не модерацию и не администрирование
    /// </summary>
    [Fact]
    public void User_SeesPersonalSectionOnly()
    {
        var markup = Render("User").Markup;

        markup.Should().Contain("Мои исследования");
        markup.Should().Contain("Сохранённые запросы");
        markup.Should().NotContain("Модерация");
        markup.Should().NotContain("Администрирование");
    }

    /// <summary>
    /// Модератор видит модерацию, но не администрирование
    /// </summary>
    [Fact]
    public void Moderator_SeesModerationWithoutAdministration()
    {
        var markup = Render("Moderator").Markup;

        markup.Should().Contain("Модерация");
        markup.Should().Contain("/moderation/quality");
        markup.Should().NotContain("Администрирование");
        markup.Should().NotContain("/admin/users");
    }

    /// <summary>
    /// Администратор получает отдельный раздел, а в меню аккаунта остаются только профиль и выход
    /// </summary>
    [Fact]
    public void Administrator_SeesAdministrationOutsideAccountMenu()
    {
        var markup = Render("Administrator").Markup;

        markup.Should().Contain("Администрирование");
        markup.Should().Contain("/admin/users");
        markup.Should().Contain("/admin/audit");

        var account = Block(markup, "nav-dropdown nav-account", "</details>");
        account.Should().Contain("Профиль");
        account.Should().Contain("Выйти");
        account.Should().NotContain("Пользователи", "админка вынесена из меню аккаунта в свой раздел");
        account.Should().Contain("nav-account-toggle", "вход в профиль — иконка, а не ник");
        account.Should().Contain("aria-label=\"Аккаунт:", "имя остаётся доступным для экранного диктора");
    }

    /// <summary>
    /// «Поиск» живёт в строке шапки и не уезжает в бургер-панель
    /// </summary>
    [Fact]
    public void SearchStaysInHeaderOutsideBurgerPanel()
    {
        var markup = Render("Administrator").Markup;

        var panel = Block(markup, "id=\"nav-menu\"", "</nav>");
        panel.Should().NotContain("href=\"/search\"", "поиск не схлопывается бургером");

        var row = Block(markup, "class=\"nav-inner\"", "</header>");
        row.Should().Contain("nav-search", "ссылка «Поиск» стоит в строке шапки");
        row.Should().Contain("href=\"/search\"");
    }

    /// <summary>
    /// Группа «Справочники» содержит четыре справочника
    /// </summary>
    [Fact]
    public void CatalogGroup_ContainsFourCatalogs()
    {
        var markup = Render().Markup;

        markup.Should().Contain("href=\"/convocations\"");
        markup.Should().Contain("href=\"/factions\"");
        markup.Should().Contain("href=\"/deputies\"");
        markup.Should().Contain("href=\"/tags\"");
    }

    /// <summary>
    /// Кнопка темы — иконка без подписи, кнопка бургер-панели связана с пунктами меню
    /// </summary>
    [Fact]
    public void ThemeAndBurger_HaveAccessibleMarkup()
    {
        var markup = Render("Administrator").Markup;

        var theme = Block(markup, "<button class=\"theme-toggle\"", "</button>");
        theme.Should().Contain("aria-label=\"Переключить тему\"");
        theme.Should().NotContain(">Тема<", "кнопка темы — иконка без текста");
        theme.Split("<svg").Length.Should().Be(3, "в кнопке темы две иконки: солнце и луна");

        var burger = Block(markup, "class=\"nav-burger\"", "</button>");
        burger.Should().Contain("aria-controls=\"nav-menu\"");
        burger.Should().Contain("aria-expanded=\"false\"");
        burger.Should().Contain("hidden", "бургер появляется только когда разделы не помещаются");
    }

    private static string Block(string markup, string start, string end)
    {
        var from = markup.IndexOf(start, StringComparison.Ordinal);
        from.Should().BeGreaterThan(-1, $"в разметке нет блока «{start}»");
        var to = markup.IndexOf(end, from, StringComparison.Ordinal);
        to.Should().BeGreaterThan(from, $"у блока «{start}» нет закрытия «{end}»");
        return markup[from..(to + end.Length)];
    }

    private IRenderedComponent<CascadingAuthenticationState> Render(params string[] roles)
    {
        Services.AddSingleton(new Mock<IAuthClient>().Object);
        Services.AddSingleton(new Mock<IClientTokenStore>().Object);
        JSInterop.Mode = JSRuntimeMode.Loose;

        var auth = Bunit.TestDoubles.FakeAuthorizationExtensions.AddTestAuthorization(this);
        if (roles.Length == 0)
        {
            auth.SetNotAuthorized();
        }
        else
        {
            auth.SetAuthorized("tester");
            auth.SetRoles(roles);
        }

        return RenderComponent<CascadingAuthenticationState>(parameters => parameters
            .AddChildContent<NavMenu>());
    }
}