using DumaLens.Api.Client;
using DumaLens.Web.Components;
using DumaLens.Web.Infrastructure;
using DumaLens.Web.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;

namespace DumaLens.Web;

/// <summary>
/// Класс программы
/// </summary>
public partial class Program
{
    /// <summary>
    /// Точка входа программы
    /// </summary>
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        builder.Services.AddRazorComponents()
            .AddInteractiveServerComponents();
        builder.Services.AddAuthorizationCore();
        // Стабильное имя приложения DataProtection: purpose не зависит от content root,
        // поэтому запуск через dotnet run, из папки bin или публикации не рвёт токены браузера
        builder.Services.AddDataProtection().SetApplicationName("DumaLens.Web");
        // Экспорт пишется во временный файл и отдаётся одноразовой ссылкой: мегабайты не идут через цепь
        builder.Services.AddSingleton<ExportDownloadStore>();
        // Метка версии собственных ассетов: старый ui.js в кэше браузера ломает JS-интероп после выкатки
        builder.Services.AddSingleton<StaticAssets>();

        // nginx — единственный вход (порт 5100 не публикуется), поэтому X-Forwarded-*
        // можно доверять целиком: иначе схема запроса остаётся http, а в логах и в лимитах
        // вместо адреса клиента оказывается адрес контейнера nginx
        builder.Services.AddHttpContextAccessor();

        // По умолчанию SecurePolicy = None, поэтому cookie уходила без Secure даже по https.
        // SameAsRequest даёт Secure за прокси (схема восстанавливается из X-Forwarded-Proto),
        // а на http-стенде и в тестовом хосте не роняет запрос, в отличие от Always
        builder.Services.AddAntiforgery(options =>
        {
            options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Strict;
        });
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
            options.ForwardLimit = 1;
        });

        var apiBaseUrl = builder.Configuration.GetValue<string>("ApiSettings:BaseUrl")
            ?? throw new InvalidOperationException("ApiSettings:BaseUrl is not configured");

        // Аутентификация (Э9): токены в ProtectedLocalStorage, состояние пользователя на цепь,
        // Bearer + авто-refresh в обработчике HttpClient
        builder.Services.AddScoped<IClientTokenStore, ClientTokenStore>();
        builder.Services.AddScoped<UserState>();
        builder.Services.AddScoped<UserStateInitializer>();
        builder.Services.AddScoped<AuthenticationStateProvider, UserStateAuthenticationStateProvider>();
        // Один семафор обновления токенов на цепь: общие для всех NSwag-клиентов цепи
        builder.Services.AddScoped<RefreshLock>();

        // Клиент без обработчика аутентификации — для обновления токенов (без рекурсии)
        builder.Services.AddHttpClient("DumaLensApi", client =>
        {
            client.BaseAddress = new Uri(apiBaseUrl);
        });

        // ReadResponseAsString: тела ошибок 422/409 нужны ApiErrorText — иначе NSwag отдаёт пустой Response
        // и интерфейс показывает только код статуса
        builder.Services.AddScoped<IAuthClient>(sp =>
            new AuthClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IUsersClient>(sp =>
            new UsersClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IVotesClient>(sp =>
            new VotesClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IBillsClient>(sp =>
            new BillsClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IFactionsClient>(sp =>
            new FactionsClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IDeputiesClient>(sp =>
            new DeputiesClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IConvocationsClient>(sp =>
            new ConvocationsClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IStatsClient>(sp =>
            new StatsClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IClassifiersClient>(sp =>
            new ClassifiersClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<ITagsClient>(sp =>
            new TagsClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IModerationClient>(sp =>
            new ModerationClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IAuditClient>(sp =>
            new AuditClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });
        builder.Services.AddScoped<IMeClient>(sp =>
            new MeClient(apiBaseUrl, CreateAuthenticatedHttpClient(sp)) { ReadResponseAsString = true });

        var app = builder.Build();
        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Error", createScopeForErrors: true);
            app.UseHsts();
        }

        // До остальных middleware: схема и IP клиента нужны antiforgery и логам
        app.UseForwardedHeaders();

        // Редирект на HTTPS включается только при настроенном https-эндпоинте:
        // демо-комплект и http-профиль работают по HTTP, иначе middleware пишет
        // предупреждение "Failed to determine the https port for redirect"
        var urls = app.Configuration["ASPNETCORE_URLS"] ?? app.Configuration["urls"];
        if (urls is not null && urls.Contains("https://", StringComparison.OrdinalIgnoreCase))
        {
            app.UseHttpsRedirection();
        }
        // Собственные ассеты подключены по фиксированным именам: без обязательной ревалидации
        // браузер может отдать старый ui.js новому коду (JS-интероп падает на несуществующей функции)
        app.UseStaticFiles(new StaticFileOptions
        {
            OnPrepareResponse = context => context.Context.Response.Headers.CacheControl = "no-cache",
        });
        app.UseAntiforgery();
        app.MapRazorComponents<App>()
            .AddInteractiveServerRenderMode();

        // Скачивание файла экспорта: ключ одноразовый и живёт ограниченное время,
        // поэтому Bearer-токен пользователя здесь не нужен и запрос идёт мимо цепи
        app.MapGet("/downloads/{key}", (string key, ExportDownloadStore store, HttpContext context) =>
        {
            if (!store.TryTake(key, out var entry))
            {
                return Results.NotFound();
            }

            context.Response.Headers.CacheControl = "no-store";
            context.Response.OnCompleted(() =>
            {
                // Оборванная загрузка не расходует ссылку: запись возвращается до истечения срока,
                // иначе файл на плохой сети приходится экспортировать заново
                if (context.RequestAborted.IsCancellationRequested)
                {
                    store.Return(key, entry);
                }
                else
                {
                    store.Delete(entry.Path);
                }

                return Task.CompletedTask;
            });
            return Results.File(entry.Path, entry.ContentType, entry.FileName);
        });

        app.Run();
    }

    /// <summary>
    /// HttpClient NSwag-клиента с Bearer-токеном и авто-refresh при 401 (scoped на цепь)
    /// </summary>
    private static HttpClient CreateAuthenticatedHttpClient(IServiceProvider provider)
    {
        var handler = new AuthDelegatingHandler(
            provider.GetRequiredService<IClientTokenStore>(),
            provider.GetRequiredService<IHttpClientFactory>(),
            provider.GetRequiredService<RefreshLock>(),
            provider.GetRequiredService<IHttpContextAccessor>())
        {
            InnerHandler = new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(2),
            },
        };
        return new HttpClient(handler, disposeHandler: false);
    }
}