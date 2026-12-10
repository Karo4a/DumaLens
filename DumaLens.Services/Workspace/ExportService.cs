using DumaLens.Common.Contracts;
using DumaLens.Entities.ValidationConstants;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;
using System.Buffers;
using System.Globalization;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace DumaLens.Services.Workspace;

/// <inheritdoc cref="IExportService"/>
/// <remarks>
/// Выборка поиска пишется в целевой поток порциями по <see cref="ExportOptions.ChunkSize"/> строк: файл на 10 000 строк
/// собирается без полного набора строк и без копии содержимого в памяти, иначе экспорт упирается
/// в лимиты памяти контейнеров (Api 384 МБ, Web 448 МБ). Размер порции — компромисс между числом
/// запросов к БД и пиком памяти на один файл.
/// </remarks>
public class ExportService : IExportService, IServiceAnchor
{
    private const string CsvContentType = "text/csv; charset=utf-8";
    private const string JsonContentType = "application/json; charset=utf-8";
    private const string CsvDelimiter = ";";
    private const string CsvLineEnding = "\r\n";

    /// <summary>
    /// Размер буфера записи CSV и начальной ёмкости буфера JSON
    /// </summary>
    private const int BufferSize = 16 * 1024;

    private static readonly JsonWriterOptions JsonWriterOptions = new()
    {
        Indented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        WriteIndented = true,
    };

    private readonly IVoteSearchService voteSearchService;
    private readonly ICollectionService collectionService;
    private readonly ExportOptions options;
    private readonly IDateTimeProvider dateTimeProvider;

    /// <summary>
    /// Конструктор
    /// </summary>
    public ExportService(
        IVoteSearchService voteSearchService,
        ICollectionService collectionService,
        ExportOptions options,
        IDateTimeProvider dateTimeProvider)
    {
        this.voteSearchService = voteSearchService;
        this.collectionService = collectionService;
        this.options = options;
        this.dateTimeProvider = dateTimeProvider;
    }

    async Task<VoteSearchExportPlanModel> IExportService.PrepareSearchExport(VoteSearchQueryModel query, string format, CancellationToken cancellationToken)
    {
        var normalized = NormalizeFormat(format);
        // Лимит проверяется до записи тела ответа: 422 уходит клиенту обычной ошибкой.
        // Число строк сохраняется в плане: запись файла не считает выборку повторно
        var total = await voteSearchService.ExportCount(query, ResolveMaxRows(), cancellationToken);
        return new VoteSearchExportPlanModel
        {
            Query = query,
            TotalCount = total,
            Format = normalized,
            FileName = BuildFileName("votes", normalized),
            ContentType = ContentTypeOf(normalized),
        };
    }

    async Task IExportService.WriteSearchExport(VoteSearchExportPlanModel plan, Stream target, CancellationToken cancellationToken)
    {
        var normalized = NormalizeFormat(plan.Format);
        if (normalized == WorkspaceValidationConstants.ExportFormatCsv)
        {
            await WriteSearchCsv(plan, target, cancellationToken);
            return;
        }

        await WriteSearchJson(plan, target, cancellationToken);
    }

    async Task<ExportFileModel> IExportService.ExportCollection(Guid collectionId, string format, Guid ownerId, CancellationToken cancellationToken)
    {
        var normalized = NormalizeFormat(format);
        var maxRows = ResolveMaxRows();
        var collection = await collectionService.Get(collectionId, ownerId, cancellationToken);
        if (collection.Items.Count > maxRows)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(
                nameof(collection.Items),
                $"Коллекция содержит {collection.Items.Count} элементов — больше лимита экспорта ({maxRows}).")]);
        }
        return normalized == WorkspaceValidationConstants.ExportFormatCsv
            ? new ExportFileModel
            {
                FileName = BuildFileName("collection", normalized),
                ContentType = CsvContentType,
                Content = BuildCollectionCsv(collection.Items),
            }
            : new ExportFileModel
            {
                FileName = BuildFileName("collection", normalized),
                ContentType = JsonContentType,
                Content = BuildCollectionJson(collection.Items),
            };
    }

    /// <summary>
    /// Пишет CSV выборки поиска порциями: шапка и строки в порядке сортировки запроса
    /// </summary>
    /// <remarks>
    /// Порция собирается в памяти и уходит в целевой поток только через асинхронную запись:
    /// синхронные операции над телом HTTP-ответа Kestrel не разрешает.
    /// </remarks>
    private async Task WriteSearchCsv(VoteSearchExportPlanModel plan, Stream target, CancellationToken cancellationToken)
    {
        var chunkSize = ResolveChunkSize();
        await target.WriteAsync(Encoding.UTF8.GetPreamble(), cancellationToken);
        using var chunk = new MemoryStream();
        await using (var writer = new StreamWriter(chunk, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), BufferSize, leaveOpen: true))
        {
            var row = new StringBuilder();
            AppendCsvRow(row, "Идентификатор", "Дата", "Созыв", "Законопроект", "Заголовок", "Стадия", "Итог", "За", "Против", "Воздержался", "Не голосовал", "Есть результаты", "Экспертная важность", "Теги");
            await writer.WriteAsync(row);
            for (var pageNumber = 1; (pageNumber - 1) * chunkSize < plan.TotalCount; pageNumber++)
            {
                var items = await voteSearchService.ExportChunk(plan, pageNumber, chunkSize, cancellationToken);
                if (items.Count == 0)
                {
                    break;
                }

                foreach (var item in items)
                {
                    row.Clear();
                    AppendCsvRow(
                        row,
                        item.SiteId.ToString(CultureInfo.InvariantCulture),
                        item.VotedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                        item.Convocation.ToString(CultureInfo.InvariantCulture),
                        item.BillNumber,
                        item.Title,
                        item.Stage.ToString(),
                        item.Outcome.ToString(),
                        item.AcceptCount.ToString(CultureInfo.InvariantCulture),
                        item.DeclineCount.ToString(CultureInfo.InvariantCulture),
                        item.AbstainCount.ToString(CultureInfo.InvariantCulture),
                        item.NoneCount.ToString(CultureInfo.InvariantCulture),
                        item.HasResults ? "да" : "нет",
                        FormatScore(item.ExpertScore),
                        string.Join("|", item.Tags.Select(tag => tag.Slug)));
                    await writer.WriteAsync(row);
                }

                await writer.FlushAsync(cancellationToken);
                await FlushChunkAsync(chunk, target, cancellationToken);
            }

            await writer.FlushAsync(cancellationToken);
            await FlushChunkAsync(chunk, target, cancellationToken);
        }
    }

    /// <summary>
    /// Пишет JSON выборки поиска порциями: массив объектов с полями выдачи и фракционной статистикой
    /// </summary>
    /// <remarks>
    /// Запись идёт в буфер, а не в поток ответа: <see cref="Utf8JsonWriter"/> сбрасывает остаток
    /// синхронным <c>Flush</c>, который Kestrel на теле ответа запрещает.
    /// </remarks>
    private async Task WriteSearchJson(VoteSearchExportPlanModel plan, Stream target, CancellationToken cancellationToken)
    {
        var chunkSize = ResolveChunkSize();
        var buffer = new ArrayBufferWriter<byte>(BufferSize);
        using var writer = new Utf8JsonWriter(buffer, JsonWriterOptions);
        writer.WriteStartArray();
        for (var pageNumber = 1; (pageNumber - 1) * chunkSize < plan.TotalCount; pageNumber++)
        {
            var items = await voteSearchService.ExportChunk(plan, pageNumber, chunkSize, cancellationToken);
            if (items.Count == 0)
            {
                break;
            }

            foreach (var item in items)
            {
                JsonSerializer.Serialize(writer, BuildSearchRow(item), JsonOptions);
            }

            writer.Flush();
            await FlushChunkAsync(buffer, target, cancellationToken);
        }

        writer.WriteEndArray();
        writer.Flush();
        await FlushChunkAsync(buffer, target, cancellationToken);
    }

    /// <summary>
    /// Отправляет собранную порцию CSV в целевой поток и освобождает буфер
    /// </summary>
    private static async Task FlushChunkAsync(MemoryStream chunk, Stream target, CancellationToken cancellationToken)
    {
        if (chunk.Length == 0)
        {
            return;
        }

        await target.WriteAsync(chunk.GetBuffer().AsMemory(0, (int)chunk.Length), cancellationToken);
        chunk.SetLength(0);
        chunk.Position = 0;
    }

    /// <summary>
    /// Отправляет собранную порцию JSON в целевой поток и освобождает буфер
    /// </summary>
    private static async Task FlushChunkAsync(ArrayBufferWriter<byte> buffer, Stream target, CancellationToken cancellationToken)
    {
        if (buffer.WrittenCount == 0)
        {
            return;
        }

        await target.WriteAsync(buffer.WrittenMemory, cancellationToken);
        buffer.Clear();
    }

    /// <summary>
    /// Строка JSON-экспорта выборки поиска (имена полей — как в API поиска)
    /// </summary>
    private static object BuildSearchRow(VoteSearchItemModel item)
        => new
        {
            siteId = item.SiteId,
            votedAt = item.VotedAt,
            convocation = item.Convocation,
            billNumber = item.BillNumber,
            title = item.Title,
            stage = item.Stage.ToString(),
            outcome = item.Outcome.ToString(),
            acceptCount = item.AcceptCount,
            declineCount = item.DeclineCount,
            abstainCount = item.AbstainCount,
            noneCount = item.NoneCount,
            hasResults = item.HasResults,
            expertScore = item.ExpertScore,
            tags = item.Tags.Select(tag => tag.Slug),
            factionStats = item.FactionStats.Select(stat => new
            {
                factionCode = stat.FactionCode,
                factionTitle = stat.FactionTitle,
                memberCount = stat.MemberCount,
                votedCount = stat.VotedCount,
                acceptCount = stat.AcceptCount,
                declineCount = stat.DeclineCount,
                abstainCount = stat.AbstainCount,
                noneCount = stat.NoneCount,
                acceptPctMembers = stat.AcceptPctMembers,
                declinePctMembers = stat.DeclinePctMembers,
                abstainPctMembers = stat.AbstainPctMembers,
                nonePctMembers = stat.NonePctMembers,
            }),
        };

    /// <summary>
    /// Лимит строк экспорта из конфигурации, приведённый к допустимому диапазону
    /// </summary>
    private int ResolveMaxRows()
        => Math.Clamp(options.MaxRows, WorkspaceValidationConstants.ExportMaxRowsMin, WorkspaceValidationConstants.ExportMaxRowsLimit);

    /// <summary>
    /// Размер порции строк из конфигурации, приведённый к допустимому диапазону
    /// </summary>
    private int ResolveChunkSize()
        => Math.Clamp(options.ChunkSize, WorkspaceValidationConstants.ExportChunkSizeMin, WorkspaceValidationConstants.ExportChunkSizeMax);

    /// <summary>
    /// Имя файла экспорта с отметкой времени
    /// </summary>
    private string BuildFileName(string prefix, string format)
        => $"{prefix}-{dateTimeProvider.UtcNow().ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.{format}";

    private static string ContentTypeOf(string normalized)
        => normalized == WorkspaceValidationConstants.ExportFormatCsv ? CsvContentType : JsonContentType;

    /// <summary>
    /// Проверяет токен формата экспорта
    /// </summary>
    private static string NormalizeFormat(string? format)
    {
        var normalized = (format ?? WorkspaceValidationConstants.ExportFormatCsv).Trim().ToLowerInvariant();
        if (normalized != WorkspaceValidationConstants.ExportFormatCsv && normalized != WorkspaceValidationConstants.ExportFormatJson)
        {
            throw new DumaLensValidationException([InvalidateItemModel.New(nameof(format), "Формат экспорта должен быть csv или json")]);
        }

        return normalized;
    }

    private static byte[] BuildCollectionCsv(IReadOnlyCollection<CollectionItemModel> items)
    {
        var builder = new StringBuilder();
        AppendCsvRow(builder, "Тип", "Ключ", "Название", "Дата", "Законопроект", "Стадия", "Итог", "Экспертная важность");
        foreach (var item in items)
        {
            AppendCsvRow(
                builder,
                item.ItemType,
                item.ItemKey,
                item.Title,
                item.VotedAt?.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                item.BillNumber,
                item.Stage?.ToString(),
                item.Outcome?.ToString(),
                FormatScore(item.ExpertScore));
        }

        return WithBom(builder.ToString());
    }

    private static byte[] BuildCollectionJson(IReadOnlyCollection<CollectionItemModel> items)
    {
        var rows = items.Select(item => new
        {
            itemType = item.ItemType,
            itemKey = item.ItemKey,
            title = item.Title,
            billNumber = item.BillNumber,
            votedAt = item.VotedAt,
            stage = item.Stage?.ToString(),
            outcome = item.Outcome?.ToString(),
            expertScore = item.ExpertScore,
            href = item.Href,
        }).ToList();
        return Encoding.UTF8.GetBytes(JsonSerializer.Serialize(rows, JsonOptions));
    }

    private static string FormatScore(decimal? score)
        => score?.ToString("0.#", CultureInfo.InvariantCulture) ?? string.Empty;

    private static void AppendCsvRow(StringBuilder builder, params string?[] cells)
    {
        builder.Append(string.Join(CsvDelimiter, cells.Select(Escape)));
        builder.Append(CsvLineEnding);
    }

    private static string Escape(string? value)
    {
        var text = value ?? string.Empty;
        if (text.IndexOfAny([CsvDelimiter[0], '"', '\r', '\n']) < 0)
        {
            return text;
        }

        return '"' + text.Replace("\"", "\"\"") + '"';
    }

    private static byte[] WithBom(string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        var preamble = Encoding.UTF8.GetPreamble();
        return preamble.Concat(bytes).ToArray();
    }
}