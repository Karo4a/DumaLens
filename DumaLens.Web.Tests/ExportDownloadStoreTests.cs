using DumaLens.Web.Infrastructure;
using FluentAssertions;
using System.Text;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Хранилище временных файлов экспорта: одноразовая ссылка, срок жизни, лимиты и уборка мусора
/// </summary>
public sealed class ExportDownloadStoreTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "dumalens-store-tests", Guid.NewGuid().ToString("N"));

    /// <inheritdoc />
    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }

    /// <summary>
    /// Опубликованный файл отдаётся по ключу один раз и удаляется после скачивания
    /// </summary>
    [Fact]
    public async Task PublishedFileShouldBeServedOnce()
    {
        using var store = CreateStore();
        string key;
        await using (var writer = store.CreateWriter())
        {
            await writer.Stream.WriteAsync(Encoding.UTF8.GetBytes("id;title"));
            key = writer.Publish("votes.csv", "text/csv; charset=utf-8");
        }

        store.TryTake(key, out var entry).Should().BeTrue();
        entry!.FileName.Should().Be("votes.csv");
        entry.ContentType.Should().Be("text/csv; charset=utf-8");
        entry.Length.Should().Be(8);
        File.Exists(entry.Path).Should().BeTrue();

        // Ключ одноразовый: повторное обращение к той же ссылке не находит файл
        store.TryTake(key, out _).Should().BeFalse();
        store.Delete(entry.Path);
        File.Exists(entry.Path).Should().BeFalse();
    }

    /// <summary>
    /// Обрыв загрузки не расходует ссылку: запись возвращается в хранилище до истечения срока
    /// </summary>
    [Fact]
    public async Task AbortedDownloadShouldKeepLink()
    {
        using var store = CreateStore();
        string key;
        await using (var writer = store.CreateWriter())
        {
            key = writer.Publish("votes.csv", "text/csv");
        }

        store.TryTake(key, out var entry).Should().BeTrue();
        store.Return(key, entry!);
        store.TryTake(key, out var again).Should().BeTrue();
        again!.Path.Should().Be(entry!.Path);
        store.Delete(again.Path);
    }

    /// <summary>
    /// Истёкший файл не отдаётся и удаляется с диска
    /// </summary>
    [Fact]
    public async Task ExpiredFileShouldNotBeServed()
    {
        using var store = CreateStore(TimeSpan.Zero);
        string key;
        await using (var writer = store.CreateWriter())
        {
            await writer.Stream.WriteAsync(Encoding.UTF8.GetBytes("id;title"));
            key = writer.Publish("votes.csv", "text/csv");
        }

        store.TryTake(key, out _).Should().BeFalse("срок жизни файла истёк");
        Directory.GetFiles(directory, "*.tmp").Should().BeEmpty();
    }

    /// <summary>
    /// Фоновая очистка убирает устаревшие записи вместе с файлами
    /// </summary>
    [Fact]
    public async Task CleanupShouldRemoveExpiredFiles()
    {
        using var store = CreateStore(TimeSpan.Zero);
        await using (var writer = store.CreateWriter())
        {
            writer.Publish("votes.csv", "text/csv");
        }

        store.CleanupExpired();
        Directory.GetFiles(directory, "*.tmp").Should().BeEmpty();
    }

    /// <summary>
    /// Неопубликованный файл (сбой экспорта, отмена) удаляется при закрытии писателя
    /// </summary>
    [Fact]
    public async Task UnpublishedFileShouldBeDeleted()
    {
        using var store = CreateStore();
        await using (var writer = store.CreateWriter())
        {
            await writer.Stream.WriteAsync(Encoding.UTF8.GetBytes("id;title"));
        }

        Directory.GetFiles(directory, "*.tmp").Should().BeEmpty();
    }

    /// <summary>
    /// Файлы прошлого запуска процесса удаляются при старте, свежие файлы соседнего экземпляра — нет
    /// </summary>
    [Fact]
    public void StartupShouldRemoveFilesFromPreviousRun()
    {
        Directory.CreateDirectory(directory);
        var stale = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        var fresh = Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp");
        File.WriteAllText(stale, "old");
        File.WriteAllText(fresh, "new");
        File.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddHours(-1));

        using var store = CreateStore();
        File.Exists(stale).Should().BeFalse("мусор упавшего экспорта не должен копиться на диске контейнера");
        File.Exists(fresh).Should().BeTrue("свежие файлы параллельного экземпляра не трогаются");
        File.Delete(fresh);
    }

    /// <summary>
    /// Сверх лимита по числу файлов вытесняются самые старые записи вместе с файлами
    /// </summary>
    [Fact]
    public async Task StoreShouldEvictOldestWhenOverLimits()
    {
        using var store = CreateStore();
        var keys = new List<string>();
        for (var index = 0; index <= ExportDownloadStore.MaxEntries; index++)
        {
            await using var writer = store.CreateWriter();
            await writer.Stream.WriteAsync(Encoding.UTF8.GetBytes("id"));
            keys.Add(writer.Publish($"votes-{index}.csv", "text/csv"));
        }

        store.TryTake(keys[0], out _).Should().BeFalse("самая старая ссылка вытеснена лимитом");
        Directory.GetFiles(directory, "*.tmp").Should().HaveCount(ExportDownloadStore.MaxEntries);
    }

    /// <summary>
    /// Хранилище в отдельном каталоге с заданными сроками
    /// </summary>
    /// <param name="lifetime">Срок жизни файла; по умолчанию — как в приложении</param>
    private ExportDownloadStore CreateStore(TimeSpan? lifetime = null)
        => new(lifetime ?? TimeSpan.FromMinutes(10), TimeSpan.FromHours(1), directory);
}