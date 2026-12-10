using DumaLens.Api.Tests.Infrastructure;
using DumaLens.Entities.Enums;
using FluentAssertions;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace DumaLens.Api.Tests;

/// <summary>
/// Интеграционные тесты Э12: экспертная важность (роль Модератор), личное рабочее место,
/// приватность сохранённых запросов и коллекций, экспорт CSV/JSON и фильтр/сортировка важности
/// </summary>
[Collection(nameof(DumaLensCollection))]
public class WorkspaceApiTests
{
    private const string BillNumber = "123456-8";

    private readonly DumaLensApiFixture fixture;
    private readonly HttpClient client;

    /// <summary>
    /// Конструктор
    /// </summary>
    public WorkspaceApiTests(DumaLensApiFixture fixture)
    {
        this.fixture = fixture;
        client = fixture.CreateClient();
    }

    /// <summary>
    /// Экспертная важность: публичное чтение, 401/403 на запись, границы и обязательное обоснование,
    /// отображение в карточке и участие в фильтре/сортировке поиска
    /// </summary>
    [SkippableFact]
    public async Task ImportanceShouldFollowRoleAndValidationContract()
    {
        Skip.IfNot(PostgreSqlAvailability.IsAvailable, "PostgreSQL недоступен — интеграционный тест пропущен (ADR-3)");
        var moderatorLogin = $"ws_mod_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, moderatorLogin, Role.Moderator);
        var moderatorToken = (await client.LoginAsync(moderatorLogin)).GetProperty("accessToken").GetString()!;
        var userLogin = $"ws_user_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, userLogin);
        var userToken = (await client.LoginAsync(userLogin)).GetProperty("accessToken").GetString()!;

        var empty = await client.GetJsonAsync($"/api/bills/{BillNumber}/importance");
        empty.GetProperty("expertScore").ValueKind.Should().Be(JsonValueKind.Null);
        (await client.GetAsync("/api/bills/999999-8/importance")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await client.PutAsJsonAsync($"/api/bills/{BillNumber}/importance", new { score = 7.5, justification = "Обоснование", methodologyVersion = "expert-v1" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.PutWithBearer($"/api/bills/{BillNumber}/importance",
            new { score = 7.5, justification = "Обоснование", methodologyVersion = "expert-v1" }, userToken))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        (await client.PutWithBearer($"/api/bills/{BillNumber}/importance",
            new { score = 11, justification = "Обоснование", methodologyVersion = "expert-v1" }, moderatorToken))
            .StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await client.PutWithBearer($"/api/bills/{BillNumber}/importance",
            new { score = 7.5, justification = " ", methodologyVersion = "expert-v1" }, moderatorToken))
            .StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await client.PutWithBearer($"/api/bills/{BillNumber}/importance",
            new { score = 7.3, justification = "Обоснование", methodologyVersion = "expert-v1" }, moderatorToken))
            .StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);

        var set = await client.PutWithBearer($"/api/bills/{BillNumber}/importance",
            new { score = 7.5, justification = "Высокая социальная значимость", methodologyVersion = "expert-v1" }, moderatorToken);
        set.StatusCode.Should().Be(HttpStatusCode.OK);
        var importance = JsonDocument.Parse(await set.Content.ReadAsStringAsync()).RootElement;
        importance.GetProperty("expertScore").GetDecimal().Should().Be(7.5m);
        importance.GetProperty("expertAssessedByName").GetString().Should().Be(moderatorLogin);
        importance.GetProperty("finalScore").ValueKind.Should().Be(JsonValueKind.Null, "вариант B в Э12 не реализуется");

        // Аудит: запись importance.set доступна Администратору и подписана номером законопроекта
        var adminLogin = $"ws_admin_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, adminLogin, Role.Administrator);
        var adminToken = (await client.LoginAsync(adminLogin)).GetProperty("accessToken").GetString()!;
        var auditResponse = await client.GetWithBearer("/api/admin/audit?entityType=billImportance&page=1&pageSize=50", adminToken);
        auditResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var auditItems = JsonDocument.Parse(await auditResponse.Content.ReadAsStringAsync()).RootElement.GetProperty("items");
        auditItems.EnumerateArray().Should().Contain(item =>
            item.GetProperty("entityLabel").GetString()!.Contains($"Экспертная важность № {BillNumber}"));

        var bill = await client.GetJsonAsync($"/api/bills/{BillNumber}");
        bill.GetProperty("importance").GetProperty("expertScore").GetDecimal().Should().Be(7.5m);
        var billImportance = await client.GetJsonAsync($"/api/bills/{BillNumber}/importance");
        billImportance.GetProperty("expertJustification").GetString().Should().Be("Высокая социальная значимость");

        var filtered = await client.GetJsonAsync($"/api/votes?billNumber={BillNumber}&minExpertImportance=7&pageSize=100");
        filtered.GetProperty("totalCount").GetInt32().Should().BeGreaterThan(0);
        var items = filtered.GetProperty("items").EnumerateArray().ToList();
        items.Should().NotBeEmpty();
        items.Should().OnlyContain(item => item.GetProperty("expertScore").GetDecimal() == 7.5m);

        var sorted = await client.GetJsonAsync($"/api/votes?sort=importanceDesc&pageSize=100");
        sorted.GetProperty("items").EnumerateArray().First().GetProperty("billNumber").GetString().Should().Be(BillNumber);
        (await client.GetAsync("/api/votes?minExpertImportance=11")).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    /// <summary>
    /// Рабочее место: без входа 401; запросы и коллекции приватны; экспорт коллекции CSV/JSON;
    /// чужие объекты недоступны (404)
    /// </summary>
    [SkippableFact]
    public async Task WorkspaceShouldBePrivateAndExportable()
    {
        Skip.IfNot(PostgreSqlAvailability.IsAvailable, "PostgreSQL недоступен — интеграционный тест пропущен (ADR-3)");
        (await client.GetAsync("/api/me/saved-queries")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.GetAsync("/api/me/collections")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.GetAsync("/api/votes/export?format=csv")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var ownerLogin = $"ws_owner_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, ownerLogin);
        var ownerToken = (await client.LoginAsync(ownerLogin)).GetProperty("accessToken").GetString()!;
        var otherLogin = $"ws_other_{Guid.NewGuid():N}";
        await AuthApiHelpers.SeedUser(fixture.Context, otherLogin);
        var otherToken = (await client.LoginAsync(otherLogin)).GetProperty("accessToken").GetString()!;

        // Сохранённые запросы
        var createQuery = await client.PostWithBearer("/api/me/saved-queries", new
        {
            name = "Алкоголь VIII",
            queryString = "/search?q=%D0%B0%D0%BB%D0%BA%D0%BE%D0%B3%D0%BE%D0%BB%D1%8C&convocation=8",
        }, ownerToken);
        createQuery.StatusCode.Should().Be(HttpStatusCode.Created);
        var queryId = JsonDocument.Parse(await createQuery.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetString()!;
        var ownerQueries = JsonDocument.Parse(await (await client.GetWithBearer("/api/me/saved-queries", ownerToken)).Content.ReadAsStringAsync()).RootElement;
        ownerQueries.EnumerateArray().Should().ContainSingle(item => item.GetProperty("id").GetString() == queryId);
        var otherQueries = JsonDocument.Parse(await (await client.GetWithBearer("/api/me/saved-queries", otherToken)).Content.ReadAsStringAsync()).RootElement;
        otherQueries.EnumerateArray().Should().NotContain(item => item.GetProperty("id").GetString() == queryId);
        (await client.PutWithBearer($"/api/me/saved-queries/{queryId}",
            new { name = "Чужой", queryString = "/search?q=x" }, otherToken)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.DeleteWithBearer($"/api/me/saved-queries/{queryId}", otherToken)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Коллекции
        var createCollection = await client.PostWithBearer("/api/me/collections", new { name = "Моя коллекция", description = "Для проверки" }, ownerToken);
        createCollection.StatusCode.Should().Be(HttpStatusCode.Created);
        var collectionId = JsonDocument.Parse(await createCollection.Content.ReadAsStringAsync()).RootElement.GetProperty("id").GetString()!;
        (await client.PostWithBearer($"/api/me/collections/{collectionId}/items",
            new { itemType = "vote", itemKey = fixture.Seed.AlcoholThird.SiteId.ToString() }, ownerToken)).StatusCode.Should().Be(HttpStatusCode.Created);
        (await client.PostWithBearer($"/api/me/collections/{collectionId}/items",
            new { itemType = "vote", itemKey = fixture.Seed.AlcoholThird.SiteId.ToString() }, ownerToken)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await client.PostWithBearer($"/api/me/collections/{collectionId}/items",
            new { itemType = "bill", itemKey = "500091-8" }, ownerToken)).StatusCode.Should().Be(HttpStatusCode.Created);
        var collection = JsonDocument.Parse(await (await client.GetWithBearer($"/api/me/collections/{collectionId}", ownerToken)).Content.ReadAsStringAsync()).RootElement;
        collection.GetProperty("items").GetArrayLength().Should().Be(2);
        collection.GetProperty("voteCount").GetInt32().Should().Be(1);
        collection.GetProperty("billCount").GetInt32().Should().Be(1);
        (await client.GetWithBearer($"/api/me/collections/{collectionId}", otherToken)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.PostWithBearer($"/api/me/collections/{collectionId}/items",
            new { itemType = "vote", itemKey = fixture.Seed.AlcoholThird.SiteId.ToString() }, otherToken)).StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await client.PostWithBearer($"/api/me/collections/{collectionId}/items",
            new { itemType = "bill", itemKey = "999999-8" }, ownerToken)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        var csv = await client.GetWithBearer($"/api/me/collections/{collectionId}/export?format=csv", ownerToken);
        csv.StatusCode.Should().Be(HttpStatusCode.OK);
        csv.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        var csvText = await csv.Content.ReadAsStringAsync();
        csvText.Should().Contain("Экспертная важность").And.Contain("500091-8");
        var json = await client.GetWithBearer($"/api/me/collections/{collectionId}/export?format=json", ownerToken);
        json.StatusCode.Should().Be(HttpStatusCode.OK);
        var jsonText = await json.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(jsonText);
        document.RootElement.GetArrayLength().Should().Be(2);
        (await client.GetWithBearer($"/api/me/collections/{collectionId}/export?format=xml", ownerToken)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        (await client.GetWithBearer($"/api/me/collections/{collectionId}/export?format=csv", otherToken)).StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Экспорт поиска
        var export = await client.GetWithBearer("/api/votes/export?format=csv&billNumber=500091-8", ownerToken);
        export.StatusCode.Should().Be(HttpStatusCode.OK);
        export.Content.Headers.ContentType!.MediaType.Should().Be("text/csv");
        export.Content.Headers.ContentDisposition!.FileNameStar.Should().EndWith(".csv");
        export.Headers.CacheControl!.NoStore.Should().BeTrue("файл с данными пользователя не кешируется");
        (await export.Content.ReadAsStringAsync()).Should().Contain("Экспертная важность");
        // JSON пишется в тело ответа через буфер: синхронный сброс писателя Kestrel на теле ответа запрещает
        var exportJson = await client.GetWithBearer("/api/votes/export?format=json&billNumber=500091-8", ownerToken);
        exportJson.StatusCode.Should().Be(HttpStatusCode.OK);
        (await exportJson.Content.ReadAsStringAsync()).Should().Contain("factionStats");
        (await client.GetWithBearer("/api/votes/export?format=xml", ownerToken)).StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }
}