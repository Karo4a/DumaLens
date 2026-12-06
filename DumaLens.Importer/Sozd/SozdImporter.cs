using DumaLens.Common.Contracts;
using DumaLens.Context;
using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Entities.Contracts;
using DumaLens.Importer.Crawl;
using DumaLens.Importer.Import;
using DumaLens.Parsing.Contracts;
using DumaLens.Parsing.Contracts.Models;
using DumaLens.Repositories.Contracts.WriteRepositories;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;
using System.Globalization;
using System.Threading.Channels;

namespace DumaLens.Importer.Sozd;

/// <summary>
/// Импорт официальных признаков законопроектов из карточек СОЗД (Э11.0)
/// </summary>
/// <remarks>
/// Обходит карточки законопроектов, уже загруженных в базу, читает паспортную таблицу
/// (<see cref="ISozdBillParser"/>) и синхронизирует официальный слой: отрасли законодательства,
/// тематический блок, форму, комитеты и примерную программу. Повторный импорт обновляет строки
/// официальных признаков по законопроекту на месте (строка ищется по коду, затем по сырой метке),
/// а исчезнувшие помечает <c>DeletedAt</c>, строки без кода в карточке получают код раздела
/// по совпадению названия (<see cref="LegalBranchCodeResolver"/>),
/// поэтому счётчики активных строк не растут (идемпотентность); <c>--resume</c> пропускает уже
/// импортированные карточки. Данные голосований не затрагиваются, карантин не используется:
/// недоступная карточка считается неудачей прогона и остаётся в журнале.
/// </remarks>
public sealed class SozdImporter
{
    private const string Source = "СОЗД";

    private readonly IReader reader;
    private readonly IUnitOfWork unitOfWork;
    private readonly DumaLensContext context;
    private readonly IBillLegalBranchWriteRepository branchWriter;
    private readonly IBillThematicBlockWriteRepository thematicBlockWriter;
    private readonly IBillOfficialAttributeWriteRepository attributeWriter;
    private readonly IClassifierCodeWriteRepository classifierCodeWriter;
    private readonly ISozdBillParser parser;
    private readonly SiteFetcher fetcher;
    private readonly RobotsChecker robots;
    private readonly ImportLog log;
    private readonly IDateTimeProvider dateTimeProvider;
    private readonly Dictionary<string, ClassifierCode> classifierCodes = new(StringComparer.Ordinal);
    private IReadOnlyDictionary<string, string> sectionCodesByName = new Dictionary<string, string>();

    /// <summary>
    /// Конструктор
    /// </summary>
    public SozdImporter(
        IReader reader,
        IUnitOfWork unitOfWork,
        DumaLensContext context,
        IBillLegalBranchWriteRepository branchWriter,
        IBillThematicBlockWriteRepository thematicBlockWriter,
        IBillOfficialAttributeWriteRepository attributeWriter,
        IClassifierCodeWriteRepository classifierCodeWriter,
        ISozdBillParser parser,
        SiteFetcher fetcher,
        RobotsChecker robots,
        ImportLog log,
        IDateTimeProvider dateTimeProvider)
    {
        this.reader = reader;
        this.unitOfWork = unitOfWork;
        this.context = context;
        this.branchWriter = branchWriter;
        this.thematicBlockWriter = thematicBlockWriter;
        this.attributeWriter = attributeWriter;
        this.classifierCodeWriter = classifierCodeWriter;
        this.parser = parser;
        this.fetcher = fetcher;
        this.robots = robots;
        this.log = log;
        this.dateTimeProvider = dateTimeProvider;
    }

    /// <summary>
    /// Импортирует официальные признаки карточек СОЗД
    /// </summary>
    /// <param name="options">Параметры импорта</param>
    /// <param name="cancellationToken">Токен отмены</param>
    public async Task<SozdSummary> Import(SozdOptions options, CancellationToken cancellationToken)
    {
        var stopwatch = Stopwatch.StartNew();
        var summary = new SozdSummary();
        // Наполненная база: миграции и построение индексов на больших таблицах идут дольше 30 с по умолчанию
        context.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));
        await context.Database.MigrateAsync(cancellationToken);
        await robots.LoadAsync(options.BaseUrl, cancellationToken);
        if (!robots.IsAllowed("/bill/"))
        {
            if (!options.AllowDisallowedRobots)
            {
                throw new InvalidOperationException(
                    "robots.txt источника запрещает обход карточек. Импорт остановлен. " +
                    "При наличии разрешения оператора источника используйте --allow-disallowed-robots.");
            }
            log.Error("robots.txt запрещает обход карточек: импорт продолжен по явному флагу --allow-disallowed-robots.");
        }
        var bills = await LoadBills(options, cancellationToken);
        if (options.Resume)
        {
            var imported = await reader.Read<BillOfficialAttribute>()
                .Select(x => x.BillId)
                .ToListAsync(cancellationToken);
            var importedIds = imported.ToHashSet();
            summary.Skipped = bills.Count(x => importedIds.Contains(x.Id));
            bills = bills.Where(x => !importedIds.Contains(x.Id)).ToList();
        }
        if (options.MaxCards > 0 && bills.Count > options.MaxCards)
        {
            bills = bills.Take(options.MaxCards).ToList();
        }

        var workers = options.Workers == 0 ? Math.Clamp(Environment.ProcessorCount / 2, 1, 4) : options.Workers;
        await LoadClassifierCodes(cancellationToken);
        log.Info($"Импорт официальных признаков СОЗД: карточек к обработке {bills.Count}, источник {options.BaseUrl}, загрузчиков {workers}, пауза {options.DelayMs} мс на каждого.");

        var channel = Channel.CreateBounded<(BillReference Bill, ParsedBillCard? Card)>(workers * 2);
        using var producerCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var produce = ProduceAsync(bills, options, workers, channel.Writer, producerCts.Token);
        try
        {
            await foreach (var (bill, card) in channel.Reader.ReadAllAsync(cancellationToken))
            {
                summary.Processed++;
                if (card == null)
                {
                    summary.Failed++;
                }
                else
                {
                    try
                    {
                        await SaveAsync(bill.Id, card, summary, cancellationToken);
                        summary.Imported++;
                    }
                    catch (Exception exception) when (exception is not OperationCanceledException)
                    {
                        // Кэш кодов классификатора наполняется только после успешного сохранения,
                        // поэтому сброс трекера не оставляет «фантомных» кодов, которых нет в базе
                        context.ChangeTracker.Clear();
                        summary.Failed++;
                        log.Error($"Карточка {bill.Number} не импортирована: {exception}");
                    }
                }

                if (summary.Processed % 100 == 0)
                {
                    log.Info($"Обработано {summary.Processed}: импортировано {summary.Imported}, пропущено {summary.Skipped}, ошибок {summary.Failed}.");
                }
            }
        }
        catch
        {
            await producerCts.CancelAsync();
            await ObserveProducerAsync(produce);
            throw;
        }

        await produce;
        summary.Elapsed = stopwatch.Elapsed;
        return summary;
    }

    /// <summary>
    /// Наблюдает завершение загрузчиков, когда потребитель уже упал: ошибки загрузчиков пишутся в журнал,
    /// чтобы исключение задачи не осталось необработанным
    /// </summary>
    private async Task ObserveProducerAsync(Task produce)
    {
        try
        {
            await produce;
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception exception)
        {
            log.Error($"Загрузчик карточек завершился ошибкой: {exception}");
        }
    }

    /// <summary>
    /// Параллельно загружает и разбирает карточки; в базу пишет один потребитель канала
    /// </summary>
    /// <remarks>
    /// Скачивание — узкое место (карточка ~2,5 МБ, 2–3 с), поэтому загрузчиков можно запускать
    /// несколько: пауза <see cref="SozdOptions.DelayMs"/> действует на каждого, фактическая частота —
    /// workers / (пауза + время ответа). Запись в контекст остаётся однопоточной: EF-контекст
    /// не потокобезопасен, поэтому сохранение делает потребитель, а не загрузчики.
    /// </remarks>
    private async Task ProduceAsync(IReadOnlyList<BillReference> bills, SozdOptions options, int workers,
        ChannelWriter<(BillReference Bill, ParsedBillCard? Card)> writer, CancellationToken cancellationToken)
    {
        try
        {
            await Parallel.ForEachAsync(bills, new ParallelOptions
            {
                MaxDegreeOfParallelism = workers,
                CancellationToken = cancellationToken,
            }, async (bill, token) =>
            {
                var url = options.BaseUrl.TrimEnd('/') + "/bill/" + Uri.EscapeDataString(bill.Number);
                var html = await fetcher.FetchAsync(url, options.DelayMs, token);
                if (html == null)
                {
                    log.Error($"Карточка {bill.Number} недоступна: {url}");
                    await writer.WriteAsync((bill, null), token);
                    return;
                }

                ParsedBillCard card;
                try
                {
                    card = parser.Parse(html);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    log.Error($"Карточка {bill.Number} не разобрана: {exception}");
                    await writer.WriteAsync((bill, null), token);
                    return;
                }

                await writer.WriteAsync((bill, card), token);
            });
        }
        finally
        {
            writer.Complete();
        }
    }

    /// <summary>
    /// Загружает список законопроектов для обработки (с фильтром по номерам)
    /// </summary>
    private async Task<List<BillReference>> LoadBills(SozdOptions options, CancellationToken cancellationToken)
    {
        var query = reader.Read<Bill>().NotDeletedAt();
        if (options.Numbers.Count > 0)
        {
            var numbers = options.Numbers.ToList();
            query = query.Where(x => numbers.Contains(x.Number));
        }
        return await query
            .OrderBy(x => x.Number)
            .Select(x => new BillReference(x.Id, x.Number))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Синхронизирует официальные признаки карточки: строки отрасли обновляются на месте,
    /// исчезнувшие помечаются удалёнными, тематический блок и атрибуты обновляются так же
    /// </summary>
    private async Task SaveAsync(Guid billId, ParsedBillCard card, SozdSummary summary, CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UtcNow();
        // Старые карточки отдают отрасль только текстом: код раздела определяется по официальному
        // названию, иначе строка остаётся текстовой — угадывать код нельзя (Docs/06, риск старых карточек)
        var branches = LegalBranchCodeResolver.Apply(card.LegalBranches, sectionCodesByName, out var resolved);
        summary.ResolvedBranches += resolved;
        var createdCodes = AddClassifierCodes(branches, now);

        await SyncBranches(billId, branches, now, summary, cancellationToken);
        await SyncThematicBlock(billId, card.ThematicBlockName, now, summary, cancellationToken);
        await SyncAttributes(billId, card, now, cancellationToken);
        summary.AttributeSets++;

        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Кэш пополняется после успешного сохранения: при сбое карточки коды остаются незакэшированными
        foreach (var code in createdCodes)
        {
            classifierCodes[code.Code] = code;
        }
    }

    /// <summary>
    /// Приводит строки отрасли законопроекта к карточке: совпавшие по коду обновляются,
    /// новые добавляются, пропавшие помечаются удалёнными
    /// </summary>
    private async Task SyncBranches(Guid billId, IReadOnlyCollection<ParsedLegalBranch> parsed, DateTimeOffset now,
        SozdSummary summary, CancellationToken cancellationToken)
    {
        var existing = await reader.Read<BillLegalBranch>()
            .NotDeletedAt()
            .Where(x => x.BillId == billId)
            .ToListAsync(cancellationToken);
        var byCode = existing
            .Where(x => x.Code != null)
            .ToDictionary(x => x.Code!, StringComparer.Ordinal);
        var consumed = new HashSet<Guid>();

        foreach (var branch in parsed)
        {
            // Сначала ищем строку по коду, затем по сырой метке и обновляем её на месте.
            // Удаление старой строки и вставка новой в одном SaveChanges опасны: EF может выполнить
            // вставку раньше обновления, и тогда метка «текст → код»/«код → текст» уронит уникальный индекс.
            BillLegalBranch? row = null;
            if (branch.Code != null && byCode.TryGetValue(branch.Code, out var codedRow) && consumed.Add(codedRow.Id))
            {
                row = codedRow;
            }
            else
            {
                var labelRow = existing.FirstOrDefault(x => !consumed.Contains(x.Id)
                    && string.Equals(x.RawLabel, branch.RawLabel, StringComparison.Ordinal));
                if (labelRow != null)
                {
                    consumed.Add(labelRow.Id);
                    row = labelRow;
                }
            }

            if (row == null)
            {
                branchWriter.Add(new BillLegalBranch
                {
                    BillId = billId,
                    Code = branch.Code,
                    RawLabel = branch.RawLabel,
                    TopCode = branch.TopCode,
                    Source = Source,
                    ImportedAt = now,
                });
            }
            else
            {
                row.Code = branch.Code;
                row.RawLabel = branch.RawLabel;
                row.TopCode = branch.TopCode;
                row.Source = Source;
                row.ImportedAt = now;
                branchWriter.Edit(row);
            }
            summary.Branches++;
        }

        foreach (var row in existing)
        {
            if (!consumed.Contains(row.Id))
            {
                branchWriter.Delete(row);
            }
        }
    }

    /// <summary>
    /// Синхронизирует тематический блок законопроекта
    /// </summary>
    private async Task SyncThematicBlock(Guid billId, string? thematicBlockName, DateTimeOffset now,
        SozdSummary summary, CancellationToken cancellationToken)
    {
        var existingBlock = await reader.Read<BillThematicBlock>()
            .FirstOrDefaultAsync(x => x.BillId == billId, cancellationToken);
        if (thematicBlockName == null)
        {
            if (existingBlock != null)
            {
                thematicBlockWriter.Delete(existingBlock);
            }
            return;
        }

        if (existingBlock == null)
        {
            thematicBlockWriter.Add(new BillThematicBlock
            {
                BillId = billId,
                TopicId = ThematicBlocksDefault.FindId(thematicBlockName),
                TopicName = thematicBlockName,
                Source = Source,
                ImportedAt = now,
            });
        }
        else
        {
            existingBlock.TopicId = ThematicBlocksDefault.FindId(thematicBlockName);
            existingBlock.TopicName = thematicBlockName;
            existingBlock.Source = Source;
            existingBlock.ImportedAt = now;
            thematicBlockWriter.Edit(existingBlock);
        }
        summary.ThematicBlocks++;
    }

    /// <summary>
    /// Синхронизирует форму, комитеты и примерную программу законопроекта
    /// </summary>
    private async Task SyncAttributes(Guid billId, ParsedBillCard card, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var attributes = await reader.Read<BillOfficialAttribute>()
            .FirstOrDefaultAsync(x => x.BillId == billId, cancellationToken);
        if (attributes == null)
        {
            attributeWriter.Add(new BillOfficialAttribute
            {
                BillId = billId,
                Form = card.Form,
                ResponsibleCommittee = card.ResponsibleCommittee,
                ProfileCommittee = card.ProfileCommittee,
                ProgramMembership = card.ProgramMembership,
                Source = Source,
                ImportedAt = now,
            });
            return;
        }

        attributes.Form = card.Form;
        attributes.ResponsibleCommittee = card.ResponsibleCommittee;
        attributes.ProfileCommittee = card.ProfileCommittee;
        attributes.ProgramMembership = card.ProgramMembership;
        attributes.Source = Source;
        attributes.ImportedAt = now;
        attributeWriter.Edit(attributes);
    }

    /// <summary>
    /// Добавляет коды классификатора, которых ещё нет в справочнике
    /// </summary>
    /// <remarks>
    /// Названия новых кодов берутся из карточки; названия уже известных разделов не перезаписываются
    /// (верхние разделы засеяны классификатором № 511). Промежуточные уровни не создаются:
    /// в карточке может прийти только лист, а выдумывать названия нельзя. Добавленные сущности
    /// кэшируются только после сохранения, чтобы сбой карточки не скрыл код от следующих прогонов.
    /// </remarks>
    private List<ClassifierCode> AddClassifierCodes(IReadOnlyCollection<ParsedLegalBranch> branches, DateTimeOffset now)
    {
        var created = new List<ClassifierCode>();
        var pending = new HashSet<string>(StringComparer.Ordinal);
        foreach (var branch in branches)
        {
            if (branch.Code == null
                || classifierCodes.ContainsKey(branch.Code)
                || !pending.Add(branch.Code))
            {
                continue;
            }
            var (level, parentCode) = GetLevelAndParent(branch.Code);
            var code = new ClassifierCode
            {
                Code = branch.Code,
                ParentCode = parentCode,
                Level = level,
                Name = branch.RawLabel,
                Source = Source + " (карточка)",
                Version = now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            };
            classifierCodeWriter.Add(code);
            created.Add(code);
        }
        return created;
    }

    /// <summary>
    /// Вычисляет уровень вложенности и код родителя по коду классификатора
    /// </summary>
    private static (int Level, string? ParentCode) GetLevelAndParent(string code)
    {
        var parts = code.Split('.');
        if (parts.Length != 3)
        {
            return (1, null);
        }
        if (parts[2] != "000")
        {
            return (3, parts[0] + "." + parts[1] + ".000");
        }
        if (parts[1] != "000")
        {
            return (2, parts[0] + ".000.000");
        }
        return (1, null);
    }

    /// <summary>
    /// Загружает справочник классификатора в кэш (повторные карточки не создают дублей кодов)
    /// </summary>
    private async Task LoadClassifierCodes(CancellationToken cancellationToken)
    {
        var codes = await reader.Read<ClassifierCode>().ToListAsync(cancellationToken);
        foreach (var code in codes)
        {
            classifierCodes[code.Code] = code;
        }
        // Соответствия старых меток читаются один раз: справочник меняется только миграцией и импортом
        var aliases = await reader.Read<LegalBranchLabelAlias>().ToListAsync(cancellationToken);
        // Индекс названий разделов верхнего уровня строится до обхода карточек: новые коды из карточек
        // в него не попадают и не влияют на уже принятые решения
        sectionCodesByName = LegalBranchCodeResolver.BuildIndex(codes, aliases);
    }

    /// <summary>
    /// Ссылка на законопроект для обхода (идентификатор и номер)
    /// </summary>
    private sealed record BillReference(Guid Id, string Number);
}