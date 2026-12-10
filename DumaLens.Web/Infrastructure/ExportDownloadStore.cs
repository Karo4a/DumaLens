using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;

namespace DumaLens.Web.Infrastructure;

/// <summary>
/// Временные файлы экспорта: сервер пишет файл на диск и отдаёт браузеру одноразовую ссылку
/// </summary>
/// <remarks>
/// Экспорт на 10 000 строк — десятки мегабайт. Передача такого файла через цепь Blazor (base64 в JS-интероп)
/// занимает сотни мегабайт в процессе Web и роняет цепь, поэтому файл публикуется в каталог временных
/// файлов, а браузер забирает его обычным GET по короткоживущему ключу. Хранилище ограничено по числу
/// и суммарному объёму файлов (вытесняются самые старые записи), а файлы, оставшиеся от прошлого
/// запуска процесса, удаляются при старте: иначе упавший экспорт оставляет мусор на диске контейнера.
/// </remarks>
public sealed class ExportDownloadStore : IDisposable
{
    /// <summary>
    /// Срок жизни опубликованного файла по умолчанию: устаревшие удаляются, даже если не были скачаны
    /// </summary>
    internal static readonly TimeSpan DefaultLifetime = TimeSpan.FromMinutes(10);

    /// <summary>
    /// Период фоновой очистки устаревших файлов по умолчанию
    /// </summary>
    internal static readonly TimeSpan DefaultCleanupInterval = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Наибольшее число одновременно опубликованных файлов (сверх лимита вытесняются самые старые)
    /// </summary>
    internal const int MaxEntries = 32;

    /// <summary>
    /// Наибольший суммарный объём опубликованных файлов (сверх лимита вытесняются самые старые)
    /// </summary>
    internal const long MaxTotalBytes = 512L * 1024 * 1024;

    private readonly ConcurrentDictionary<string, ExportDownloadEntry> entries = new(StringComparer.Ordinal);
    private readonly TimeSpan lifetime;
    private readonly string directory;
    private readonly Timer timer;

    /// <summary>
    /// Конструктор: создаёт каталог временных файлов, убирает файлы прошлых запусков и включает очистку
    /// </summary>
    public ExportDownloadStore()
        : this(DefaultLifetime, DefaultCleanupInterval, Path.Combine(Path.GetTempPath(), "dumalens-exports"))
    {
    }

    /// <summary>
    /// Конструктор с настраиваемым каталогом и сроками (тесты, нестандартное развёртывание)
    /// </summary>
    /// <param name="lifetime">Срок жизни опубликованного файла</param>
    /// <param name="cleanupInterval">Период фоновой очистки</param>
    /// <param name="directory">Каталог временных файлов</param>
    internal ExportDownloadStore(TimeSpan lifetime, TimeSpan cleanupInterval, string directory)
    {
        this.lifetime = lifetime;
        this.directory = directory;
        Directory.CreateDirectory(directory);
        RemoveAbandonedFiles();
        timer = new Timer(_ => CleanupExpired(), null, cleanupInterval, cleanupInterval);
    }

    /// <summary>
    /// Создаёт запись для записи очередного файла экспорта
    /// </summary>
    /// <returns>Писатель: поток для содержимого и публикация файла в хранилище</returns>
    public ExportDownloadWriter CreateWriter()
        => new(this, Path.Combine(directory, Guid.NewGuid().ToString("N") + ".tmp"));

    /// <summary>
    /// Забирает опубликованный файл по ключу (ссылка одноразовая)
    /// </summary>
    /// <param name="key">Ключ скачивания</param>
    /// <param name="entry">Запись файла, если ключ существует и не истёк</param>
    /// <returns>true — файл можно отдавать браузеру</returns>
    public bool TryTake(string key, [NotNullWhen(true)] out ExportDownloadEntry? entry)
    {
        if (!entries.TryRemove(key, out var found))
        {
            entry = null;
            return false;
        }

        if (found.ExpiresAt <= DateTimeOffset.UtcNow)
        {
            TryDelete(found.Path);
            entry = null;
            return false;
        }

        entry = found;
        return true;
    }

    /// <summary>
    /// Возвращает запись в хранилище: обрыв скачивания не должен расходовать одноразовую ссылку
    /// </summary>
    /// <param name="key">Ключ скачивания</param>
    /// <param name="entry">Запись, забранная через <see cref="TryTake"/></param>
    internal void Return(string key, ExportDownloadEntry entry)
    {
        if (entry.ExpiresAt > DateTimeOffset.UtcNow)
        {
            entries.TryAdd(key, entry);
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        timer.Dispose();
        foreach (var key in entries.Keys)
        {
            if (entries.TryRemove(key, out var entry))
            {
                TryDelete(entry.Path);
            }
        }
    }

    /// <summary>
    /// Публикует готовый файл: ключ одноразовый, файл живёт не дольше срока жизни хранилища
    /// </summary>
    /// <param name="path">Путь к записанному файлу</param>
    /// <param name="fileName">Имя файла для браузера</param>
    /// <param name="contentType">MIME-тип содержимого</param>
    /// <param name="length">Размер файла в байтах (учитывается в суммарном лимите)</param>
    /// <returns>Ключ скачивания</returns>
    internal string Publish(string path, string fileName, string contentType, long length)
    {
        var key = Guid.NewGuid().ToString("N");
        entries[key] = new ExportDownloadEntry(path, fileName, contentType, length, DateTimeOffset.UtcNow.Add(lifetime));
        EnforceLimits();
        return key;
    }

    /// <summary>
    /// Удаляет файл (после отправки браузеру или при отмене записи)
    /// </summary>
    /// <param name="path">Путь к файлу</param>
    internal void Delete(string path) => TryDelete(path);

    /// <summary>
    /// Удаляет устаревшие записи вместе с файлами
    /// </summary>
    internal void CleanupExpired()
    {
        var now = DateTimeOffset.UtcNow;
        foreach (var pair in entries)
        {
            if (pair.Value.ExpiresAt > now)
            {
                continue;
            }

            if (entries.TryRemove(pair.Key, out var entry))
            {
                TryDelete(entry.Path);
            }
        }
    }

    /// <summary>
    /// Вытесняет самые старые записи, пока хранилище не уложится в лимиты по числу и объёму файлов
    /// </summary>
    private void EnforceLimits()
    {
        var totalBytes = entries.Values.Sum(entry => entry.Length);
        foreach (var pair in entries.OrderBy(pair => pair.Value.ExpiresAt))
        {
            if (entries.Count <= MaxEntries && totalBytes <= MaxTotalBytes)
            {
                return;
            }

            if (entries.TryRemove(pair.Key, out var evicted))
            {
                totalBytes -= evicted.Length;
                TryDelete(evicted.Path);
            }
        }
    }

    /// <summary>
    /// Удаляет файлы, оставшиеся от прошлого запуска процесса (упавший экспорт, рестарт контейнера)
    /// </summary>
    /// <remarks>
    /// Удаляются только файлы старше срока жизни: параллельно работающий экземпляр приложения
    /// в общем каталоге свои свежие файлы не теряет
    /// </remarks>
    private void RemoveAbandonedFiles()
    {
        var threshold = DateTime.UtcNow - lifetime;
        try
        {
            foreach (var path in Directory.EnumerateFiles(directory, "*.tmp"))
            {
                try
                {
                    if (File.GetLastWriteTimeUtc(path) < threshold)
                    {
                        File.Delete(path);
                    }
                }
                catch (IOException)
                {
                    // Файл занят другим процессом: удалится при следующем запуске или очистке ОС
                }
                catch (UnauthorizedAccessException)
                {
                    // Файл недоступен: удалять нечего
                }
            }
        }
        catch (IOException)
        {
            // Каталог недоступен на чтение: публикация сообщит об ошибке отдельно
        }
        catch (UnauthorizedAccessException)
        {
            // Каталог недоступен на чтение: публикация сообщит об ошибке отдельно
        }
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
            // Файл уже недоступен или занят другим процессом: временный каталог чистится ОС
        }
        catch (UnauthorizedAccessException)
        {
            // То же: удалять нечего
        }
    }
}

/// <summary>
/// Опубликованный файл экспорта
/// </summary>
/// <param name="Path">Путь к файлу во временном каталоге</param>
/// <param name="FileName">Имя файла для браузера</param>
/// <param name="ContentType">MIME-тип содержимого</param>
/// <param name="Length">Размер файла в байтах</param>
/// <param name="ExpiresAt">Момент, после которого файл удаляется</param>
public sealed record ExportDownloadEntry(string Path, string FileName, string ContentType, long Length, DateTimeOffset ExpiresAt);

/// <summary>
/// Писатель файла экспорта: поток для содержимого и публикация в <see cref="ExportDownloadStore"/>
/// </summary>
public sealed class ExportDownloadWriter : IAsyncDisposable
{
    private readonly ExportDownloadStore store;
    private readonly string path;
    private readonly FileStream stream;
    private bool published;

    /// <summary>
    /// Конструктор
    /// </summary>
    /// <param name="store">Хранилище опубликованных файлов</param>
    /// <param name="path">Путь к временному файлу</param>
    internal ExportDownloadWriter(ExportDownloadStore store, string path)
    {
        this.store = store;
        this.path = path;
        stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, 64 * 1024, useAsync: true);
    }

    /// <summary>
    /// Поток, в который пишется содержимое файла экспорта
    /// </summary>
    public Stream Stream => stream;

    /// <summary>
    /// Публикует записанный файл и возвращает ключ одноразовой ссылки
    /// </summary>
    /// <param name="fileName">Имя файла для браузера</param>
    /// <param name="contentType">MIME-тип содержимого</param>
    /// <returns>Ключ скачивания</returns>
    public string Publish(string fileName, string contentType)
    {
        var length = stream.Length;
        stream.Flush(flushToDisk: false);
        stream.Dispose();
        var key = store.Publish(path, fileName, contentType, length);
        published = true;
        return key;
    }

    /// <summary>
    /// Закрывает поток; неопубликованный файл удаляется
    /// </summary>
    public async ValueTask DisposeAsync()
    {
        await stream.DisposeAsync().ConfigureAwait(false);
        if (!published)
        {
            store.Delete(path);
        }
    }
}