using Bunit;
using DumaLens.Api.Client;
using DumaLens.Web.Components.Pages.Me;
using DumaLens.Web.Infrastructure;
using DumaLens.Web.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using System.Security.Claims;
using System.Text;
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
        // Экспорт коллекции отдаётся одноразовой ссылкой через хранилище временных файлов
        Services.AddSingleton<ExportDownloadStore>();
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

    /// <summary>
    /// Экспорт коллекции публикует временный файл и передаёт браузеру одноразовую ссылку на него
    /// </summary>
    [Fact]
    public void ExportShouldPublishOneTimeLink()
    {
        var id = Guid.NewGuid();
        var directory = Path.Combine(Path.GetTempPath(), "dumalens-page-tests", Guid.NewGuid().ToString("N"));
        using var store = new ExportDownloadStore(TimeSpan.FromMinutes(10), TimeSpan.FromHours(1), directory);
        var me = new Mock<IMeClient>();
        me.Setup(client => client.GetCollectionsAsync()).ReturnsAsync(new List<CollectionApiModel>
        {
            new() { Id = id, Name = "Моя коллекция", VoteCount = 1, BillCount = 0 },
        });
        me.Setup(client => client.GetCollectionAsync(id)).ReturnsAsync(new CollectionApiModel
        {
            Id = id,
            Name = "Моя коллекция",
            VoteCount = 1,
            Items = new List<CollectionItemApiModel>
            {
                new() { ItemType = "vote", ItemKey = "42", Title = "Голосование № 42", Href = "/votes/42" },
            },
        });
        var payload = Encoding.UTF8.GetBytes("Идентификатор;Заголовок\r\n42;Голосование № 42\r\n");
        me.Setup(client => client.ExportCollectionAsync(id, "csv")).ReturnsAsync(new FileResponse(
            200,
            new Dictionary<string, IEnumerable<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["Content-Type"] = ["text/csv; charset=utf-8"],
                ["Content-Disposition"] = ["attachment; filename=collection-20261206-120000.csv"],
            },
            new MemoryStream(payload),
            null!,
            null!));
        Services.AddSingleton(me.Object);
        Services.AddSingleton(new UserState());
        Services.AddSingleton(store);
        JSInterop.Mode = JSRuntimeMode.Strict;
        JSInterop.SetupVoid("dlDownloadUrl", _ => true);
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
        cut.FindAll("button").First(button => button.TextContent.Contains("Экспорт CSV")).Click();

        cut.WaitForAssertion(() => JSInterop.VerifyInvoke("dlDownloadUrl"));
        var invocation = JSInterop.Invocations["dlDownloadUrl"].Single();
        var url = invocation.Arguments[0] as string;
        url.Should().StartWith("http", "ссылка строится от BaseUri приложения").And.Contain("/downloads/");
        var link = url!;
        var key = link[(link.LastIndexOf('/') + 1)..];
        store.TryTake(key, out var entry).Should().BeTrue("ссылка ведёт к опубликованному файлу");
        entry!.FileName.Should().Be("collection-20261206-120000.csv");
        entry.ContentType.Should().Be("text/csv; charset=utf-8", "тип берётся из ответа Api");
        File.ReadAllText(entry.Path).Should().Contain("Голосование № 42");
        cut.Markup.Should().NotContain("Не удалось", "ошибка не показывается при успешном экспорте");
        store.Delete(entry.Path);
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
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