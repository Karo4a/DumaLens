using Bunit;
using DumaLens.Api.Client;
using DumaLens.Web.Components.Pages.Me;
using DumaLens.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Security.Claims;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Страница коллекций: переименование не теряет состав выбранной коллекции (Э12)
/// </summary>
public class CollectionsPageTests : TestContext
{
    /// <summary>
    /// После сохранения названия таблица элементов остаётся: списочная модель не заменяет выбранную
    /// </summary>
    [Fact]
    public void UpdateCollectionShouldKeepItems()
    {
        var id = Guid.NewGuid();
        var me = new Mock<IMeClient>();
        me.Setup(client => client.GetCollectionsAsync()).ReturnsAsync(new List<CollectionApiModel>
        {
            new() { Id = id, Name = "Моя коллекция", VoteCount = 1, BillCount = 0 },
        });
        me.Setup(client => client.GetCollectionAsync(id)).ReturnsAsync(new CollectionApiModel
        {
            Id = id,
            Name = "Моя коллекция",
            Description = "Странные голосования",
            VoteCount = 1,
            Items = new List<CollectionItemApiModel>
            {
                new() { ItemType = "vote", ItemKey = "42", Title = "Голосование № 42", Href = "/votes/42" },
            },
        });
        me.Setup(client => client.UpdateCollectionAsync(id, It.IsAny<UpdateCollectionRequestApiModel>()))
            .ReturnsAsync(new CollectionApiModel { Id = id, Name = "Моя коллекция (новое)", VoteCount = 1 });
        Services.AddSingleton(me.Object);
        Services.AddSingleton(new UserState());
        JSInterop.Mode = JSRuntimeMode.Loose;
        Services.AddAuthorization();
        Services.AddSingleton<IAuthorizationService>(new AllowAllAuthorizationService());
        Services.AddSingleton<AuthenticationStateProvider>(_ => new StaticAuthenticationStateProvider(
            new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()), new Claim(ClaimTypes.Role, "User")],
                "Test"))));

        var cut = RenderComponent<CascadingAuthenticationState>(parameters => parameters
            .AddChildContent<Collections>());
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Моя коллекция"));
        cut.FindAll("button").First(button => button.TextContent.Contains("Моя коллекция")).Click();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Голосование № 42"));
        cut.Markup.Should().Contain("Странные голосования", "описание видно в режиме просмотра");
        cut.FindAll("button").First(button => button.TextContent.Contains("Изменить")).Click();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Сохранить коллекцию"));
        cut.FindAll("input.ctl").Skip(2).First().Change("Моя коллекция (новое)");
        cut.FindAll("button").First(button => button.TextContent.Contains("Сохранить коллекцию")).Click();
        cut.WaitForAssertion(() => cut.Markup.Should().Contain("Моя коллекция (новое)"));
        cut.Markup.Should().Contain("Голосование № 42", "правка названия не удаляет элементы из таблицы");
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