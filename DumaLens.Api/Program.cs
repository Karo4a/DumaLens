using AutoMapper;
using DumaLens.Api.Controllers;
using DumaLens.Api.Infrastructure;
using DumaLens.Api.Infrastructure.Authorization;
using DumaLens.Api.Models.Exceptions;
using DumaLens.Common;
using DumaLens.Common.Contracts;
using DumaLens.Common.Extensions;
using DumaLens.Context;
using DumaLens.Context.Contracts;
using DumaLens.Entities.Enums;
using DumaLens.Repositories;
using DumaLens.Services;
using DumaLens.Services.Auth;
using DumaLens.Services.Contracts;
using DumaLens.Services.Infrastructure;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;

namespace DumaLens.Api;

/// <summary>
/// Класс программы
/// </summary>
public class Program
{
    /// <summary>
    /// Точка входа программы
    /// </summary>
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);
        var controllers = builder.Services.AddControllers(opt =>
        {
            opt.Filters.Add<DumaLensExceptionFilter>();
        })
        .AddJsonOptions(opt =>
        {
            // Enum контракта §04.5 — строковые имена (ThirdReading, Accepted, ...)
            opt.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });
        if (builder.Environment.EnvironmentName == EnvironmentProvider.IntegrationEnvironment)
        {
            controllers.AddControllersAsServices();
        }

        // Единый контракт ошибок параметров: 422 { errors: [{ field, message }] } вместо ProblemDetails 400
        builder.Services.Configure<ApiBehaviorOptions>(options =>
        {
            options.InvalidModelStateResponseFactory = context =>
            {
                var errors = context.ModelState
                    .Where(item => item.Value?.Errors.Count > 0)
                    .SelectMany(item => item.Value!.Errors.Select(_ => new
                    {
                        field = item.Key,
                        message = $"Некорректное значение параметра «{item.Key}»",
                    }))
                    .ToList();
                return new UnprocessableEntityObjectResult(new { errors });
            };
        });
        builder.Services.AddEndpointsApiExplorer();
        builder.Services.AddSwaggerGen(c =>
        {
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Name = "Authorization",
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Введите ваш JWT токен"
            });
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
            var baseDirectory = AppContext.BaseDirectory;
            c.IncludeXmlComments(Path.Combine(baseDirectory, "DumaLens.Api.xml"));
            c.IncludeXmlComments(Path.Combine(baseDirectory, "DumaLens.Api.Models.xml"));
            c.SchemaFilter<EnumNameSchemaFilter>();
            c.EnableAnnotations();
            // allOf-обёртка для $ref-свойств: OpenAPI 3.0 игнорирует description рядом с голым $ref,
            // из-за чего XML-описания enum-свойств (stage/outcome/source/result) терялись в спеке
            c.UseAllOfToExtendReferenceSchemas();
            c.CustomOperationIds(apiDescription =>
                $"{apiDescription.ActionDescriptor.RouteValues["controller"]}_{apiDescription.ActionDescriptor.RouteValues["action"]}");
        });
        builder.Services.AddHealthChecks();
        var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
        builder.Services.AddDbContext<DumaLensContext>(options =>
            options.UseNpgsql(connectionString));
        builder.Services.AddScoped<IReader>(x => x.GetRequiredService<DumaLensContext>());
        builder.Services.AddScoped<IWriter>(x => x.GetRequiredService<DumaLensContext>());
        builder.Services.AddScoped<IUnitOfWork>(x => x.GetRequiredService<DumaLensContext>());
        // Справочники фильтров кешируются в памяти: данные меняются только импортом
        builder.Services.AddMemoryCache();
        builder.Services.RegisterAssemblyInterfacesAssignableTo<IServiceAnchor>(ServiceLifetime.Scoped);
        builder.Services.RegisterAssemblyInterfacesAssignableTo<IRepositoryAnchor>(ServiceLifetime.Scoped);
        builder.Services.AddSingleton<IDateTimeProvider, DateTimeProvider>();
        // Лимит строк экспорта — конфигурация (по умолчанию 10 000, 17-roles-design.md §7.3)
        builder.Services.AddSingleton(provider =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            return configuration.GetSection(ExportOptions.SectionName).Get<ExportOptions>() ?? new ExportOptions();
        });
        builder.Services.AddSingleton(_ =>
        {
            var mapConfig = new MapperConfiguration(cfg =>
            {
                cfg.AddProfile<ServiceProfile>();
                cfg.AddProfile<ApiMapper>();
            });
            var mapper = mapConfig.CreateMapper();
            return mapper;
        });
        var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
            ?? ["http://localhost:5100", "https://localhost:5101"];
        builder.Services.AddCors(options =>
        {
            options.AddPolicy("AllowBlazorClient", policy =>
            {
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            });
        });
        // Аутентификация и роли (Э9, 07-security.md): JWT JWS HMAC-SHA256, иерархия ролей, rate limit логина.
        // AuthOptions связывается лениво из DI: конфигурация тестового хоста применяется после регистрации сервисов в Main
        builder.Services.AddSingleton(provider =>
        {
            var configuration = provider.GetRequiredService<IConfiguration>();
            var authOptions = configuration.GetSection(AuthOptions.SectionName).Get<AuthOptions>() ?? new AuthOptions();
            if (string.IsNullOrWhiteSpace(authOptions.SigningKey))
            {
                if (provider.GetRequiredService<IWebHostEnvironment>().IsProduction())
                {
                    throw new InvalidOperationException("Auth:SigningKey не настроен: задайте ключ подписи JWT (base64, не менее 32 байт) через переменную окружения Auth__SigningKey или user-secrets (О-7)");
                }
                // Временный ключ на время жизни процесса: сессии инвалидируются при перезапуске.
                // Для развёртывания ключ генерируется один раз и хранится в конфигурации (Docs/08-deployment.md)
                authOptions.SigningKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
                provider.GetRequiredService<ILogger<Program>>().LogWarning("Auth:SigningKey не настроен — используется временный ключ на время жизни процесса; сессии не переживут перезапуск. Для production задайте Auth__SigningKey");
            }
            // Fail-fast: некорректный ключ/диапазоны — отказ запуска с понятной ошибкой, а не 500 при первом логине
            authOptions.Validate();
            return authOptions;
        });
        builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer();
        builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
            .Configure<AuthOptions>((options, authOptions) =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = authOptions.Issuer,
                    ValidateAudience = true,
                    ValidAudience = authOptions.Audience,
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Convert.FromBase64String(authOptions.SigningKey)),
                    RoleClaimType = ClaimTypes.Role,
                    NameClaimType = ClaimTypes.Name,
                };
                options.Events = new JwtBearerEvents
                {
                    // 403 с телом в формате контракта: временный пароль либо недостаточная роль
                    OnForbidden = async context =>
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        var temporaryPassword = context.HttpContext.User.FindFirstValue(TokenService.TemporaryPasswordClaimType) == "true";
                        var message = temporaryPassword
                            ? "Требуется смена временного пароля"
                            : "Недостаточно прав для этого действия";
                        await context.Response.WriteAsJsonAsync(new ApiExceptionDetail(message));
                    },
                };
            });
        builder.Services.AddAuthorization(options =>
        {
            // Политика по умолчанию ([Authorize] без имени): аутентификация + запрет временного пароля.
            // [AllowAnonymous]-эндпоинты авторизацию не проходят — публичное чтение не затрагивается
            options.DefaultPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .AddRequirements(new TemporaryPasswordRequirement())
                .Build();
            options.AddPolicy(AuthorizationPolicies.Moderator, policy =>
            {
                policy.Requirements.Add(new MinimumRoleRequirement(Role.Moderator));
                policy.Requirements.Add(new TemporaryPasswordRequirement());
            });
            options.AddPolicy(AuthorizationPolicies.Administrator, policy =>
            {
                policy.Requirements.Add(new MinimumRoleRequirement(Role.Administrator));
                policy.Requirements.Add(new TemporaryPasswordRequirement());
            });
        });
        builder.Services.AddSingleton<IAuthorizationHandler, MinimumRoleHandler>();
        builder.Services.AddSingleton<IAuthorizationHandler, TemporaryPasswordHandler>();
        // Api слушает только внутреннюю сеть (порт не публикуется, наружу смотрит nginx),
        // поэтому заголовкам X-Forwarded-* можно доверять целиком: без этого лимиты
        // считались по адресу Web-контейнера, то есть одним ведром на всех пользователей
        builder.Services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownNetworks.Clear();
            options.KnownProxies.Clear();
            options.ForwardLimit = 1;
        });
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, cancellationToken) =>
            {
                if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                {
                    context.HttpContext.Response.Headers.RetryAfter =
                        ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
                }
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new { message = "Слишком много запросов. Повторите позже" }, cancellationToken);
            };
            options.AddPolicy(AuthController.LoginRateLimitPolicy, CreateFixedWindowPartition);
            options.AddPolicy(AuthController.ChangePasswordRateLimitPolicy, CreateFixedWindowPartition);
            return;

            // Фиксированное окно на IP клиента: за прокси это X-Forwarded-For, который
            // проставляет Web; политики логина и смены пароля — раздельные бюджеты
            static RateLimitPartition<string> CreateFixedWindowPartition(HttpContext httpContext)
            {
                var authOptions = httpContext.RequestServices.GetRequiredService<AuthOptions>();
                return RateLimitPartition.GetFixedWindowLimiter(
                    httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = authOptions.LoginRateLimitPermitLimit,
                        Window = TimeSpan.FromSeconds(authOptions.LoginRateLimitWindowSeconds),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 0,
                    });
            }
        });
        // Фоновая очистка утративших силу refresh-токенов (суточный таймер)
        builder.Services.AddHostedService<TokenCleanupBackgroundService>();
        var app = builder.Build();
        // Первым в конвейере: схема и адрес клиента нужны редиректу на HTTPS, лимитам и логам,
        // а за прокси без этого RemoteIpAddress остаётся адресом контейнера Web
        app.UseForwardedHeaders();
        if (app.Environment.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }
        // Редирект на HTTPS включается только при настроенном https-эндпоинте:
        // демо-комплект и http-профиль работают по HTTP, иначе middleware пишет
        // предупреждение "Failed to determine the https port for redirect"
        var urls = app.Configuration["ASPNETCORE_URLS"] ?? app.Configuration["urls"];
        if (urls is not null && urls.Contains("https://", StringComparison.OrdinalIgnoreCase))
        {
            app.UseHttpsRedirection();
        }
        app.UseRouting();
        app.UseCors("AllowBlazorClient");
        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();
        app.MapControllers();
        app.MapHealthChecks("/health");
        app.Run();
    }
}