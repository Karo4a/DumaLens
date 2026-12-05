using DumaLens.Api.Tests.Infrastructure;
using FluentAssertions;
using System.Net.Http.Json;
using System.Text.Json;
using Xunit;

namespace DumaLens.Api.Tests;

/// <summary>
/// Интеграционные тесты справочников официальных признаков СОЗД (Э11.0)
/// </summary>
[Collection(nameof(DumaLensCollection))]
public class ClassifiersApiTests
{
    private readonly HttpClient client;

    /// <summary>
    /// Конструктор
    /// </summary>
    public ClassifiersApiTests(DumaLensApiFixture fixture)
    {
        client = fixture.CreateClient();
    }

    [SkippableFact]
    public async Task GetCatalog_ReturnsClassifierCodesAndSixThematicBlocks()
    {
        Skip.IfNot(PostgreSqlAvailability.IsAvailable, "PostgreSQL недоступен — интеграционный тест пропущен (ADR-3)");

        // Arrange
        // Act
        var root = await client.GetJsonAsync("/api/classifiers");

        // Assert
        var sections = root.GetProperty("legalBranches").EnumerateArray().ToList();
        sections.Should().HaveCount(20);
        sections[0].GetProperty("code").GetString().Should().Be("010.000.000");
        sections.Should().Contain(x => x.GetProperty("code").GetString() == "030.000.000"
            && x.GetProperty("title").GetString() == "Гражданское право");
        sections.Should().OnlyContain(x => x.GetProperty("level").GetInt32() == 1);
        sections[0].TryGetProperty("parentCode", out var parent).Should().BeTrue();
        parent.ValueKind.Should().Be(JsonValueKind.Null);
        var topics = root.GetProperty("thematicBlocks").EnumerateArray().ToList();
        topics.Should().HaveCount(6);
        topics.Should().Contain(x => x.GetProperty("id").GetInt32() == 62699
            && x.GetProperty("name").GetString() == "Экономическая политика");
    }
}