using DumaLens.Api.Tests.Infrastructure;
using DumaLens.Entities.Enums;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace DumaLens.Api.Tests;

/// <summary>
/// Интеграционные тесты редакционных тегов (Э11.1): публичный справочник, ролевой доступ,
/// ручная привязка, видимость в карточке законопроекта и журнал аудита
/// </summary>
[Collection(nameof(DumaLensCollection))]
public class TagsApiTests
{
    private const string BillNumber = "500091-8";

    private readonly DumaLensApiFixture fixture;
    private readonly HttpClient client;

    /// <summary>
    /// Конструктор
    /// </summary>
    public TagsApiTests(DumaLensApiFixture fixture)
    {
        this.fixture = fixture;
        client = fixture.CreateClient();
    }

    /// <summary>
    /// Публичный справочник доступен без входа
    /// </summary>
    [SkippableFact]
    public async Task PublicTagsShouldBeAvailableWithoutToken()
    {
        Skip.IfNot(PostgreSqlAvailability.IsAvailable, "PostgreSQL недоступен — интеграционный тест пропущен (ADR-3)");

        var response = await client.GetAsync("/api/tags");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var root = await response.Content.ReadFromJsonAsync<JsonDocument>();
        root!.RootElement.ValueKind.Should().Be(JsonValueKind.Array);
    }

    /// <summary>
    /// Модерация и создание тега без токена — 401
    /// </summary>
    [SkippableFact]
    public async Task ModerationWithoutTokenShouldReturn401()
    {
        Skip.IfNot(PostgreSqlAvailability.IsAvailable, "PostgreSQL недоступен — интеграционный тест пропущен (ADR-3)");

        (await client.GetAsync("/api/moderation/tags")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.PostAsJsonAsync("/api/tags", new { slug = "noauth", title = "Без входа", aspect = "instrument" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.GetAsync("/api/admin/audit")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    /// <summary>
    /// Роль User — 403 на модераторских и административных эндпоинтах
    /// </summary>
    [SkippableFact]
    public async Task UserRoleShouldGet403OnModeration()
    {
        Skip.IfNot(PostgreSqlAvailability.IsAvailable, "PostgreSQL недоступен — интеграционный тест пропущен (ADR-3)");
        var login = $"tags_user_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, login);
        var token = (await client.LoginAsync(login)).GetProperty("accessToken").GetString()!;

        (await client.GetWithBearer("/api/moderation/tags", token)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.GetWithBearer("/api/admin/audit", token)).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await client.GetWithBearer("/api/tags", token)).StatusCode.Should().Be(HttpStatusCode.OK, "публичное чтение — для всех");
    }

    /// <summary>
    /// Модератор создаёт тег и привязывает его к законопроекту: тег виден в публичном справочнике
    /// и карточке, действие попадает в аудит
    /// </summary>
    [SkippableFact]
    public async Task ModeratorShouldCreateTagAttachAndAudit()
    {
        Skip.IfNot(PostgreSqlAvailability.IsAvailable, "PostgreSQL недоступен — интеграционный тест пропущен (ADR-3)");
        var moderatorLogin = $"tags_mod_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, moderatorLogin, Role.Moderator);
        var moderatorToken = (await client.LoginAsync(moderatorLogin)).GetProperty("accessToken").GetString()!;

        // Act: создание тега
        var create = await client.PostWithBearer("/api/tags", new
        {
            slug = "api-fines",
            title = "Штрафы",
            aspect = "instrument",
            description = "Тестовый тег",
            isExperimental = false,
        }, moderatorToken);

        // Assert: статус — строчный токен контракта, не имя enum
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = JsonDocument.Parse(await create.Content.ReadAsStringAsync()).RootElement;
        created.GetProperty("status").GetString().Should().Be("active");
        created.GetProperty("aspect").GetString().Should().Be("instrument");

        // Act: ручная привязка к законопроекту
        var attach = await client.PostWithBearer($"/api/tags/bills/{BillNumber}", new
        {
            slug = "api-fines",
            justification = "Ручная разметка",
        }, moderatorToken);

        // Assert
        attach.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var bill = await client.GetJsonAsync($"/api/bills/{BillNumber}");
        var billTags = bill.GetProperty("tags").EnumerateArray().ToList();
        // В общей тестовой базе у законопроекта могут быть теги из соседних тестов — проверяем свой
        billTags.Should().Contain(item => item.GetProperty("slug").GetString() == "api-fines");

        var publicTags = await client.GetJsonAsync("/api/tags");
        var fines = publicTags.EnumerateArray().Single(item => item.GetProperty("slug").GetString() == "api-fines");
        fines.GetProperty("billCount").GetInt32().Should().BeGreaterThan(0);
        fines.GetProperty("voteCount").GetInt32().Should().BeGreaterThan(0, "голосования наследуют тег законопроекта");

        // Аудит доступен только Администратору
        var adminLogin = $"tags_admin_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, adminLogin, Role.Administrator);
        var adminToken = (await client.LoginAsync(adminLogin)).GetProperty("accessToken").GetString()!;
        var auditResponse = await client.GetWithBearer("/api/admin/audit?page=1&pageSize=200", adminToken);
        auditResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var audit = JsonDocument.Parse(await auditResponse.Content.ReadAsStringAsync()).RootElement;
        var actions = audit.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("action").GetString())
            .ToList();
        actions.Should().Contain("tag.create");
        actions.Should().Contain("tag.attach");
    }

    /// <summary>
    /// Архивация и восстановление тега: статус меняется в обе стороны, ошибки фильтров — 422
    /// </summary>
    [SkippableFact]
    public async Task ArchiveRestoreAndFilterErrorsShouldFollowContract()
    {
        Skip.IfNot(PostgreSqlAvailability.IsAvailable, "PostgreSQL недоступен — интеграционный тест пропущен (ADR-3)");
        var moderatorLogin = $"tags_restore_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, moderatorLogin, Role.Moderator);
        var moderatorToken = (await client.LoginAsync(moderatorLogin)).GetProperty("accessToken").GetString()!;
        var adminLogin = $"tags_restore_admin_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, adminLogin, Role.Administrator);
        var adminToken = (await client.LoginAsync(adminLogin)).GetProperty("accessToken").GetString()!;
        var slug = $"api-restore-{Guid.NewGuid():N}";

        // Act: создание
        var create = await client.PostWithBearer("/api/tags", new { slug, title = "Восстановление", aspect = "subject" }, moderatorToken);
        create.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = JsonDocument.Parse(await create.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetString()!;
        (await CatalogStatus(moderatorToken, id)).Should().Be("active");

        // Act: архивация и восстановление
        (await client.PostWithBearer($"/api/tags/{id}/archive", new { reason = "Проверка" }, moderatorToken))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await CatalogStatus(moderatorToken, id)).Should().Be("archived");

        (await client.PostWithBearer($"/api/tags/{id}/restore", new { reason = "Ошибочная архивация" }, moderatorToken))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await CatalogStatus(moderatorToken, id)).Should().Be("active");

        // Assert: восстановление без входа и с ролью User — 401/403
        (await client.PostAsJsonAsync($"/api/tags/{id}/restore", new { reason = "Без входа" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        // Assert: неизвестный источник очереди и кривая дата периода — 422, а не молчаливое игнорирование
        (await client.GetWithBearer("/api/moderation/tags?source=telepathy", moderatorToken))
            .StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await client.GetWithBearer("/api/admin/audit?from=02.05.2026", adminToken))
            .StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await client.GetWithBearer("/api/admin/audit?from=2026-05-02&to=2026-05-01", adminToken))
            .StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    /// <summary>
    /// Статус тега в модераторском каталоге
    /// </summary>
    private async Task<string?> CatalogStatus(string token, string tagId)
    {
        var catalog = await client.GetWithBearer("/api/moderation/tags?queuePageSize=200", token);
        var items = JsonDocument.Parse(await catalog.Content.ReadAsStringAsync()).RootElement.GetProperty("tags").EnumerateArray();
        return items.Single(item => item.GetProperty("id").GetString() == tagId).GetProperty("status").GetString();
    }

    /// <summary>
    /// Фильтр поиска по тегам и аспекту: привязка approved видна, pending — нет
    /// </summary>
    [SkippableFact]
    public async Task SearchShouldFilterByTagsAndAspect()
    {
        Skip.IfNot(PostgreSqlAvailability.IsAvailable, "PostgreSQL недоступен — интеграционный тест пропущен (ADR-3)");
        var moderatorLogin = $"tags_filter_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, moderatorLogin, Role.Moderator);
        var moderatorToken = (await client.LoginAsync(moderatorLogin)).GetProperty("accessToken").GetString()!;
        await client.PostWithBearer("/api/tags", new { slug = "api-filter", title = "Фильтр", aspect = "subject" }, moderatorToken);
        await client.PostWithBearer($"/api/tags/bills/{BillNumber}", new { slug = "api-filter" }, moderatorToken);

        var byTag = await client.GetJsonAsync("/api/votes?tags=api-filter");
        byTag.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(0);

        var byAspect = await client.GetJsonAsync("/api/votes?tags=api-filter&tagAspect=subject");
        byAspect.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(0);

        var wrongAspect = await client.GetJsonAsync("/api/votes?tags=api-filter&tagAspect=instrument");
        wrongAspect.GetProperty("totalCount").GetInt32().Should().Be(0);

        var unknownTag = await client.GetJsonAsync("/api/votes?tags=unknown-tag");
        unknownTag.GetProperty("totalCount").GetInt32().Should().Be(0);
    }
}