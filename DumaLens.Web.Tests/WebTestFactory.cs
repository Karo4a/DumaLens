using DumaLens.Api.Client;
using DumaLens.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;
using System.Security.Claims;

namespace DumaLens.Web.Tests;

/// <summary>
/// Фабрика Web-хоста с моками клиентов Api (данные подменяются, HTTP к Api не выполняется)
/// </summary>
public sealed class WebTestFactory : WebApplicationFactory<Program>
{
    /// <summary>
    /// Мок клиента голосований
    /// </summary>
    public Mock<IVotesClient> Votes { get; } = new();

    /// <summary>
    /// Мок клиента законопроектов
    /// </summary>
    public Mock<IBillsClient> Bills { get; } = new();

    /// <summary>
    /// Мок клиента фракций
    /// </summary>
    public Mock<IFactionsClient> Factions { get; } = new();

    /// <summary>
    /// Мок клиента депутатов
    /// </summary>
    public Mock<IDeputiesClient> Deputies { get; } = new();

    /// <summary>
    /// Мок клиента созывов
    /// </summary>
    public Mock<IConvocationsClient> Convocations { get; } = new();

    /// <summary>
    /// Мок клиента сводки
    /// </summary>
    public Mock<IStatsClient> Stats { get; } = new();

    /// <summary>
    /// Мок клиента справочников официальных признаков
    /// </summary>
    public Mock<IClassifiersClient> Classifiers { get; } = new();

    /// <summary>
    /// Мок клиента аутентификации
    /// </summary>
    public Mock<IAuthClient> Auth { get; } = new();

    /// <summary>
    /// Мок клиента пользователей
    /// </summary>
    public Mock<IUsersClient> Users { get; } = new();

    /// <summary>
    /// Мок клиента редакционных тегов
    /// </summary>
    public Mock<ITagsClient> Tags { get; } = new();

    /// <summary>
    /// Мок клиента модерации тегов
    /// </summary>
    public Mock<IModerationClient> Moderation { get; } = new();

    /// <summary>
    /// Мок клиента журнала аудита
    /// </summary>
    public Mock<IAuditClient> Audit { get; } = new();

    /// <summary>
    /// Мок клиента личного рабочего места (Э12)
    /// </summary>
    public Mock<IMeClient> Me { get; } = new();

    /// <summary>
    /// Роль предзаполненного пользователя цепи: если задана, защищённые страницы видят
    /// аутентифицированного пользователя уже на пререндере (Moderator/Administrator)
    /// </summary>
    public string? TestRole { get; init; }

    /// <summary>
    /// Конструктор: публичный справочник тегов по умолчанию пуст
    /// </summary>
    public WebTestFactory()
    {
        Tags.Setup(client => client.GetAllAsync()).ReturnsAsync(new List<TagApiModel>());
        Me.Setup(client => client.GetSavedQueriesAsync())
            .ReturnsAsync(new List<SavedQueryApiModel>());
        Me.Setup(client => client.GetSavedQueriesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<SavedQueryApiModel>());
        Me.Setup(client => client.GetCollectionsAsync())
            .ReturnsAsync(new List<CollectionApiModel>());
        Me.Setup(client => client.GetCollectionsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<CollectionApiModel>());
    }

    /// <summary>
    /// Подмена клиентов Api моками в контейнере хоста
    /// </summary>
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IVotesClient>();
            services.RemoveAll<IBillsClient>();
            services.RemoveAll<IFactionsClient>();
            services.RemoveAll<IDeputiesClient>();
            services.RemoveAll<IConvocationsClient>();
            services.RemoveAll<IStatsClient>();
            services.RemoveAll<IClassifiersClient>();
            services.RemoveAll<IAuthClient>();
            services.RemoveAll<IUsersClient>();
            services.RemoveAll<ITagsClient>();
            services.RemoveAll<IModerationClient>();
            services.RemoveAll<IAuditClient>();
            services.RemoveAll<IMeClient>();
            services.AddSingleton(Votes.Object);
            services.AddSingleton(Bills.Object);
            services.AddSingleton(Factions.Object);
            services.AddSingleton(Deputies.Object);
            services.AddSingleton(Convocations.Object);
            services.AddSingleton(Stats.Object);
            services.AddSingleton(Classifiers.Object);
            services.AddSingleton(Auth.Object);
            services.AddSingleton(Users.Object);
            services.AddSingleton(Tags.Object);
            services.AddSingleton(Moderation.Object);
            services.AddSingleton(Audit.Object);
            services.AddSingleton(Me.Object);

            if (TestRole != null)
            {
                // Пререндер защищённых страниц: состояние цепи уже заполнено, AuthorizeView видит роль
                services.RemoveAll<UserState>();
                services.AddScoped(_ =>
                {
                    var state = new UserState();
                    state.SetFrom(Guid.NewGuid(), "moderator", "Тестовый модератор", "moderator@example.test", TestRole, false);
                    return state;
                });
                services.RemoveAll<AuthenticationStateProvider>();
                services.AddScoped<AuthenticationStateProvider>(_ => new StaticAuthenticationStateProvider(TestRole));
                // Восстановление состояния цепи (MainLayout) не должно сбрасывать пользователя в анонима:
                // токен есть, профиль отдаёт Api-мок с той же ролью
                services.RemoveAll<IClientTokenStore>();
                services.AddScoped<IClientTokenStore, StubTokenStore>();
                Auth.Setup(client => client.GetProfileAsync(It.IsAny<CancellationToken>()))
                    .ReturnsAsync(new UserProfileApiModel
                    {
                        Id = Guid.NewGuid(),
                        Login = "moderator",
                        Name = "Тестовый модератор",
                        Email = "moderator@example.test",
                        Role = TestRole,
                        PasswordIsTemporary = false,
                    });
            }
        });
    }

    /// <summary>
    /// Провайдер состояния аутентификации с заранее заданной ролью (без разбора токена)
    /// </summary>
    private sealed class StaticAuthenticationStateProvider : AuthenticationStateProvider
    {
        private readonly AuthenticationState state;

        public StaticAuthenticationStateProvider(string role)
        {
            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
                    new Claim(ClaimTypes.Name, "moderator"),
                    new Claim(ClaimTypes.Role, role),
                ],
                "Test");
            state = new AuthenticationState(new ClaimsPrincipal(identity));
        }

        public override Task<AuthenticationState> GetAuthenticationStateAsync() => Task.FromResult(state);
    }

    /// <summary>
    /// Хранилище токенов-заглушка: браузера в тестовом хосте нет, токен всегда «есть»
    /// </summary>
    private sealed class StubTokenStore : IClientTokenStore
    {
        public Task<string?> GetAccessTokenAsync() => Task.FromResult<string?>("test-access-token");

        public Task<string?> GetRefreshTokenAsync() => Task.FromResult<string?>("test-refresh-token");

        public Task SetTokensAsync(string accessToken, string refreshToken) => Task.CompletedTask;

        public Task ClearAsync() => Task.CompletedTask;
    }
}