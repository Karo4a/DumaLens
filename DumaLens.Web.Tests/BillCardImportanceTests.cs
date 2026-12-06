using Bunit;
using DumaLens.Api.Client;
using DumaLens.Web.Components.Pages;
using DumaLens.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Security.Claims;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Карточка законопроекта: просмотр и правка экспертной оценки разделены (Э12)
/// </summary>
public class BillCardImportanceTests : TestContext
{
    /// <summary>
    /// Форма открывается кнопкой, шаг шкалы проверяется до обращения к Api
    /// </summary>
    [Fact]
    public void ImportanceForm_OpensOnEditAndValidatesStepBeforeApi()
    {
        var bills = new Mock<IBillsClient>();
        bills.Setup(client => client.GetCardAsync("500091-8")).ReturnsAsync(TestData.Bill500091());
        Services.AddSingleton(bills.Object);
        Services.AddSingleton(new Mock<IMeClient>().Object);
        Services.AddSingleton(new UserState());
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddAuthorization();
        Services.AddSingleton<IAuthorizationService>(new AllowAllAuthorizationService());
        Services.AddSingleton<AuthenticationStateProvider>(_ => new StaticAuthenticationStateProvider(
            new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, "Moderator")],
                "Test"))));

        var cut = RenderComponent<CascadingAuthenticationState>(parameters => parameters
            .AddChildContent<BillCard>(child => child.Add(card => card.Number, "500091-8")));

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Выставить оценку"));
        cut.Markup.Should().NotContain("Сохранить оценку", "форма скрыта до нажатия «Выставить оценку»");

        cut.FindAll("button").First(button => button.TextContent.Contains("Выставить оценку")).Click();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Сохранить оценку"));
        cut.Markup.Should().Contain("из 2000 символов", "у обоснования есть счётчик");

        cut.FindAll("textarea").First().Input("Проверка шага");
        cut.FindAll("input.ctl").First().Change("7,3");
        cut.FindAll("button").First(button => button.TextContent.Contains("Сохранить оценку")).Click();

        cut.WaitForAssertion(() => cut.Markup.Should().Contain("с шагом 0,5"));
        bills.Verify(client => client.SetImportanceAsync(It.IsAny<string>(), It.IsAny<SetImportanceRequestApiModel>()), Times.Never);
    }

    private sealed class AllowAllAuthorizationService : IAuthorizationService
    {
        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, IEnumerable<IAuthorizationRequirement> requirements)
            => Task.FromResult(AuthorizationResult.Success());

        public Task<AuthorizationResult> AuthorizeAsync(ClaimsPrincipal user, object? resource, string policyName)
            => Task.FromResult(AuthorizationResult.Success());
    }

    private sealed class StaticAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly AuthenticationState state;

        public StaticAuthenticationStateProvider(ClaimsPrincipal user) => state = new AuthenticationState(user);

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(state);
    }
}