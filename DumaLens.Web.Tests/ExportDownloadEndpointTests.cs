using DumaLens.Web.Infrastructure;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Text;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Скачивание файла экспорта по одноразовой ссылке `/downloads/{key}`
/// </summary>
public sealed class ExportDownloadEndpointTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "dumalens-endpoint-tests", Guid.NewGuid().ToString("N"));
    private readonly ExportDownloadStore store;
    private readonly WebApplicationFactory<Program> factory;

    /// <summary>
    /// Конструктор: тестовое хранилище в отдельном каталоге подменяет приложение в хосте
    /// </summary>
    public ExportDownloadEndpointTests()
    {
        store = new ExportDownloadStore(TimeSpan.FromMinutes(10), TimeSpan.FromHours(1), directory);
        factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ApiSettings:BaseUrl", "http://127.0.0.1:1");
            builder.ConfigureTestServices(services => services.AddSingleton(store));
        });
    }

    /// <inheritdoc />
    public void Dispose()
    {
        factory.Dispose();
        store.Dispose();
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Опубликованный файл отдаётся браузеру и удаляется; повторный запрос — 404
    /// </summary>
    [Fact]
    public async Task PublishedFileShouldBeDownloadedOnce()
    {
        var key = await Publish("id;title\r\n1;Первое голосование\r\n");
        using var client = factory.CreateClient();

        var response = await client.GetAsync(new Uri("/downloads/" + key, UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Content.Headers.ContentType!.ToString().Should().Be("text/csv; charset=utf-8");
        response.Content.Headers.ContentDisposition!.FileName.Should().Be("votes.csv");
        (await response.Content.ReadAsStringAsync()).Should().Contain("Первое голосование");
        Directory.GetFiles(directory, "*.tmp").Should().BeEmpty("файл удаляется после отправки");

        var repeated = await client.GetAsync(new Uri("/downloads/" + key, UriKind.Relative));
        repeated.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Неизвестный ключ — 404 без обращения к Api
    /// </summary>
    [Fact]
    public async Task UnknownKeyShouldReturnNotFound()
    {
        using var client = factory.CreateClient();
        var response = await client.GetAsync(new Uri("/downloads/" + Guid.NewGuid().ToString("N"), UriKind.Relative));
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    /// <summary>
    /// Публикует файл в тестовом хранилище и возвращает ключ скачивания
    /// </summary>
    /// <param name="content">Содержимое файла</param>
    private async Task<string> Publish(string content)
    {
        await using var writer = store.CreateWriter();
        await writer.Stream.WriteAsync(Encoding.UTF8.GetBytes(content));
        return writer.Publish("votes.csv", "text/csv; charset=utf-8");
    }
}