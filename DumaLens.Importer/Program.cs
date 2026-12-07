using DumaLens.Context;
using DumaLens.Importer.Crawl;
using DumaLens.Importer.Import;
using DumaLens.Importer.Sozd;
using DumaLens.Importer.Stats;
using DumaLens.Importer.Verify;
using DumaLens.Services.Auth;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.CommandLine;

namespace DumaLens.Importer;

/// <summary>
/// CLI импортёра: импорт архива, сверка с паспортом, обход живого сайта, служебные команды и миграции схемы
/// </summary>
internal class Program
{
    private static async Task<int> Main(string[] args)
    {
        var connectionOption = new Option<string?>("--connection", "Строка подключения PostgreSQL; по умолчанию — переменная окружения ConnectionStrings__DefaultConnection");

        var root = new RootCommand("DumaLens: импорт архива голосований Госдумы, обход живого сайта, сверка контрольных сумм и пересчёт фракционных агрегатов");
        root.AddGlobalOption(connectionOption);

        var zipOption = new Option<FileInfo>("--zip", "Путь к архиву vote-master.zip")
        {
            IsRequired = true,
        };
        var batchOption = new Option<int>("--batch", () => 500, "Размер пачки голосований в одной транзакции");
        var resumeOption = new Option<bool>("--resume", "Пропускать голосования, уже загруженные в базу (продолжение после сбоя)");
        var logOption = new Option<FileInfo?>("--log", "Файл журнала импорта (дополнительно к stdout)");
        var maxFilesOption = new Option<int>("--max-files", () => 0, "Ограничить число обрабатываемых файлов архива (0 — все); для пробных прогонов");
        var bulkOption = new Option<bool>("--bulk", "Bulk-режим для пустых таблиц: вторичные индексы и FK удаляются на время импорта и восстанавливаются после (существенно быстрее)");
        var workersOption = new Option<int>("--workers", () => 0, "Число параллельных задач разбора JSON (0 — автоматически по числу процессоров)");

        var importCommand = new Command("import-archive", "Потоковый импорт архива vote-master.zip в PostgreSQL");
        importCommand.AddOption(zipOption);
        importCommand.AddOption(batchOption);
        importCommand.AddOption(resumeOption);
        importCommand.AddOption(logOption);
        importCommand.AddOption(maxFilesOption);
        importCommand.AddOption(bulkOption);
        importCommand.AddOption(workersOption);
        importCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var zip = invocationContext.ParseResult.GetValueForOption(zipOption)!;
            var batch = invocationContext.ParseResult.GetValueForOption(batchOption);
            var resume = invocationContext.ParseResult.GetValueForOption(resumeOption);
            var logFile = invocationContext.ParseResult.GetValueForOption(logOption);
            var maxFiles = invocationContext.ParseResult.GetValueForOption(maxFilesOption);
            var bulk = invocationContext.ParseResult.GetValueForOption(bulkOption);
            var workers = invocationContext.ParseResult.GetValueForOption(workersOption);
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            if (batch < 1)
            {
                Console.Error.WriteLine("--batch должен быть не меньше 1");
                invocationContext.ExitCode = 1;
                return;
            }

            if (maxFiles < 0)
            {
                Console.Error.WriteLine("--max-files должен быть неотрицательным");
                invocationContext.ExitCode = 1;
                return;
            }

            if (workers < 0)
            {
                Console.Error.WriteLine("--workers должен быть неотрицательным");
                invocationContext.ExitCode = 1;
                return;
            }

            if (!zip.Exists)
            {
                Console.Error.WriteLine($"Архив не найден: {zip.FullName}");
                invocationContext.ExitCode = 1;
                return;
            }

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFile?.FullName);
                var importer = provider.GetRequiredService<ArchiveImporter>();
                var options = new ImportOptions
                {
                    ZipPath = zip.FullName,
                    BatchSize = batch,
                    Resume = resume,
                    MaxFiles = maxFiles,
                    Bulk = bulk,
                    Workers = workers,
                };
                await importer.Import(options, cancellationToken);
                invocationContext.ExitCode = 0;
            }
            catch (OperationCanceledException)
            {
                Console.Error.WriteLine("Импорт прерван. Повторный запуск с --resume продолжит с необработанных голосований.");
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Импорт завершился ошибкой: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(importCommand);

        var reportOption = new Option<FileInfo?>("--report", "Файл отчёта сверки (дополнительно к stdout)");
        var verifyCommand = new Command("verify", "Сверка контрольных сумм базы с паспортом архива (Docs/02-data-sources.md, §2.2)");
        verifyCommand.AddOption(reportOption);
        verifyCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var reportFile = invocationContext.ParseResult.GetValueForOption(reportOption);
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFilePath: null);
                var verifier = provider.GetRequiredService<ArchiveVerifier>();
                var report = await verifier.Verify(cancellationToken);
                var text = report.Render();
                Console.WriteLine(text);
                if (reportFile != null)
                {
                    await File.WriteAllTextAsync(reportFile.FullName, text, cancellationToken);
                }

                invocationContext.ExitCode = report.IsSuccess ? 0 : 1;
            }
            catch (OperationCanceledException)
            {
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Сверка завершилась ошибкой: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(verifyCommand);

        var recalcCommand = new Command("recalc-stats", "Полный пересчёт фракционных агрегатов (VoteFactionStats) из индивидуальных голосов — после исправления данных или карантина");
        recalcCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFilePath: null);
                var recalculator = provider.GetRequiredService<StatsRecalculator>();
                var summary = await recalculator.Recalc(cancellationToken);
                Console.WriteLine($"Пересчитано строк VoteFactionStats: {summary.RowsRebuilt:N0} за {summary.Elapsed:hh\\:mm\\:ss}");
                invocationContext.ExitCode = 0;
            }
            catch (OperationCanceledException)
            {
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Пересчёт завершился ошибкой: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(recalcCommand);

        var normalizeTitlesCommand = new Command("normalize-titles", "Очистка ведущих служебных маркеров «*»/«**» в заголовках голосований (идемпотентно; новые импорты уже пишут очищенный заголовок)");
        normalizeTitlesCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFilePath: null);
                var renormalizer = provider.GetRequiredService<TitleRenormalizer>();
                var summary = await renormalizer.Run(cancellationToken);
                Console.WriteLine($"Очищено заголовков: {summary.TitlesUpdated:N0} за {summary.Elapsed.TotalSeconds:F1} с");
                invocationContext.ExitCode = 0;
            }
            catch (OperationCanceledException)
            {
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Очистка заголовков завершилась ошибкой: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(normalizeTitlesCommand);

        var branchDryRunOption = new Option<bool>("--dry-run", "Только посчитать совпадения, не записывая код в базу");
        var normalizeBranchesCommand = new Command("normalize-branches", "Заполнить код отрасли у строк, где в карточке СОЗД был только текст: код раздела определяется по названию (идемпотентно)");
        normalizeBranchesCommand.AddOption(branchDryRunOption);
        normalizeBranchesCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var dryRun = invocationContext.ParseResult.GetValueForOption(branchDryRunOption);
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFilePath: null);
                await using var scope = provider.CreateAsyncScope();
                var context = scope.ServiceProvider.GetRequiredService<DumaLensContext>();
                // Таблица отрасли большая: миграции и пакетные обновления идут дольше 30 с по умолчанию
                context.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));
                await context.Database.MigrateAsync(cancellationToken);
                var normalizer = scope.ServiceProvider.GetRequiredService<LegalBranchNormalizer>();
                var summary = await normalizer.Run(dryRun, cancellationToken);
                Console.WriteLine(dryRun
                    ? "Режим замера: изменения не записываются"
                    : "Режим применения: строки обновляются в базе");
                Console.WriteLine($"Строк без кода: {summary.Scanned:N0}; код определён по названию: {summary.Resolved:N0}; осталось текстовых: {summary.Unresolved:N0}; схлопнуто дублей: {summary.Duplicates:N0}; время {summary.Elapsed.TotalSeconds:F1} с");
                invocationContext.ExitCode = 0;
            }
            catch (OperationCanceledException)
            {
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"normalize-branches: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(normalizeBranchesCommand);

        var restoreSchemaCommand = new Command("restore-schema", "Довосстановление схемы потоковых таблиц (индексы, FK, триггеры) после аварийного завершения bulk-импорта — без повторного импорта данных");
        restoreSchemaCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFilePath: null);
                var schema = provider.GetRequiredService<BulkLoadSchema>();
                await schema.PrepareAsync(bulk: false, cancellationToken);
                await schema.RestoreAsync(cancellationToken);
                Console.WriteLine("Схема потоковых таблиц восстановлена: отсутствующие индексы и FK созданы, триггеры включены.");
                invocationContext.ExitCode = 0;
            }
            catch (OperationCanceledException)
            {
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Восстановление схемы завершилось ошибкой: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(restoreSchemaCommand);

        var convocationOption = new Option<int>("--convocation", () => 0, "Номер созыва 1–9 (0 — все созывы)");
        var fromPageOption = new Option<int>("--from-page", () => 1, "Начальная страница листинга (возобновление обхода)");
        var delayOption = new Option<int>("--delay-ms", () => 1000, "Пауза между запросами к сайту, мс (вежливость; рекомендуется >= 500)");
        var crawlBatchOption = new Option<int>("--batch", () => 100, "Размер пачки карточек в одной транзакции");
        var maxCardsOption = new Option<int>("--max-cards", () => 0, "Ограничить число обрабатываемых карточек (0 — все); для пробных прогонов");
        var parallelOption = new Option<int>("--parallel", () => 1, "Число одновременных запросов карточек (1 — последовательно; рекомендуется <= 8)");
        var baseUrlOption = new Option<string>("--base-url", () => CrawlOptions.DefaultBaseUrl, "Базовый URL сайта (для локальных фикстур)");
        var crawlLogOption = new Option<FileInfo?>("--log", "Файл журнала обхода (дополнительно к stdout)");

        var crawlCommand = new Command("crawl", "Обход живого сайта: листинги созывов, добор итога/процента, загрузка новых карточек (Э7)");
        crawlCommand.AddOption(convocationOption);
        crawlCommand.AddOption(fromPageOption);
        crawlCommand.AddOption(delayOption);
        crawlCommand.AddOption(crawlBatchOption);
        crawlCommand.AddOption(maxCardsOption);
        crawlCommand.AddOption(parallelOption);
        crawlCommand.AddOption(baseUrlOption);
        crawlCommand.AddOption(crawlLogOption);
        crawlCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var convocation = invocationContext.ParseResult.GetValueForOption(convocationOption);
            var fromPage = invocationContext.ParseResult.GetValueForOption(fromPageOption);
            var delayMs = invocationContext.ParseResult.GetValueForOption(delayOption);
            var batch = invocationContext.ParseResult.GetValueForOption(crawlBatchOption);
            var maxCards = invocationContext.ParseResult.GetValueForOption(maxCardsOption);
            var parallel = invocationContext.ParseResult.GetValueForOption(parallelOption);
            var baseUrl = invocationContext.ParseResult.GetValueForOption(baseUrlOption) ?? CrawlOptions.DefaultBaseUrl;
            var logFile = invocationContext.ParseResult.GetValueForOption(crawlLogOption);
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            if (convocation is < 0 or > 9)
            {
                Console.Error.WriteLine("--convocation должен быть 0 (все созывы) или 1–9");
                invocationContext.ExitCode = 1;
                return;
            }

            if (fromPage < 1)
            {
                Console.Error.WriteLine("--from-page должен быть не меньше 1");
                invocationContext.ExitCode = 1;
                return;
            }

            if (delayMs < 0)
            {
                Console.Error.WriteLine("--delay-ms должен быть неотрицательным");
                invocationContext.ExitCode = 1;
                return;
            }

            if (batch < 1)
            {
                Console.Error.WriteLine("--batch должен быть не меньше 1");
                invocationContext.ExitCode = 1;
                return;
            }

            if (maxCards < 0)
            {
                Console.Error.WriteLine("--max-cards должен быть неотрицательным");
                invocationContext.ExitCode = 1;
                return;
            }

            if (parallel < 1)
            {
                Console.Error.WriteLine("--parallel должен быть не меньше 1");
                invocationContext.ExitCode = 1;
                return;
            }

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFile?.FullName);
                var crawler = provider.GetRequiredService<VoteCrawler>();
                var options = new CrawlOptions
                {
                    BaseUrl = baseUrl,
                    Convocation = convocation,
                    FromPage = fromPage,
                    DelayMs = delayMs,
                    BatchSize = batch,
                    MaxCards = maxCards,
                    Parallel = parallel,
                };
                var summary = await crawler.Crawl(options, cancellationToken);
                Console.WriteLine($"Обход завершён: новых голосований {summary.NewVotes}, добор итога {summary.OutcomeBackfilled}, пропущено {summary.CardsSkipped}, отсутствует {summary.MissingIds}, карантин {summary.Quarantined}; индивидуальных голосов {summary.DeputyVotesImported}, агрегатов {summary.FactionStatsImported}; длительность {summary.Elapsed.TotalSeconds:F0} с.");
                invocationContext.ExitCode = 0;
            }
            catch (OperationCanceledException)
            {
                Console.Error.WriteLine("Обход прерван. Повторный запуск пропустит уже загруженные карточки; для листингов используйте --from-page.");
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Обход завершился ошибкой: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(crawlCommand);

        var sozdNumbersOption = new Option<string?>("--number", "Номера законопроектов через запятую (по умолчанию — все законопроекты базы)");
        var sozdResumeOption = new Option<bool>("--resume", "Пропускать карточки, официальные признаки которых уже импортированы");
        var sozdDelayOption = new Option<int>("--delay-ms", () => 500, "Пауза между запросами карточек СОЗД, мс");
        var sozdWorkersOption = new Option<int>("--workers", () => 1, "Число параллельных загрузчиков карточек (1 — последовательно, 0 — авто, не больше 4)");
        var sozdMaxCardsOption = new Option<int>("--max-cards", () => 0, "Ограничить число карточек (0 — все); для пробных прогонов");
        var sozdBaseUrlOption = new Option<string>("--base-url", () => SozdOptions.DefaultBaseUrl, "Базовый URL СОЗД (для локальных фикстур)");
        var sozdLogOption = new Option<FileInfo?>("--log", "Файл журнала импорта официальных признаков (дополнительно к stdout)");
        var sozdRobotsOption = new Option<bool>("--allow-disallowed-robots", "Выполнять импорт, даже если robots.txt источника запрещает обход (только при наличии разрешения оператора источника)");

        var importSozdCommand = new Command("import-sozd", "Импорт официальных признаков карточек СОЗД: отрасли законодательства, тематический блок, форма, комитеты, примерная программа (Э11.0)");
        importSozdCommand.AddOption(sozdNumbersOption);
        importSozdCommand.AddOption(sozdResumeOption);
        importSozdCommand.AddOption(sozdDelayOption);
        importSozdCommand.AddOption(sozdWorkersOption);
        importSozdCommand.AddOption(sozdMaxCardsOption);
        importSozdCommand.AddOption(sozdBaseUrlOption);
        importSozdCommand.AddOption(sozdLogOption);
        importSozdCommand.AddOption(sozdRobotsOption);
        importSozdCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var numbersRaw = invocationContext.ParseResult.GetValueForOption(sozdNumbersOption);
            var resume = invocationContext.ParseResult.GetValueForOption(sozdResumeOption);
            var delayMs = invocationContext.ParseResult.GetValueForOption(sozdDelayOption);
            var workers = invocationContext.ParseResult.GetValueForOption(sozdWorkersOption);
            var maxCards = invocationContext.ParseResult.GetValueForOption(sozdMaxCardsOption);
            var baseUrl = invocationContext.ParseResult.GetValueForOption(sozdBaseUrlOption) ?? SozdOptions.DefaultBaseUrl;
            var logFile = invocationContext.ParseResult.GetValueForOption(sozdLogOption);
            var allowDisallowedRobots = invocationContext.ParseResult.GetValueForOption(sozdRobotsOption);
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            if (delayMs < 0)
            {
                Console.Error.WriteLine("--delay-ms должен быть неотрицательным");
                invocationContext.ExitCode = 1;
                return;
            }

            if (workers < 0)
            {
                Console.Error.WriteLine("--workers должен быть неотрицательным");
                invocationContext.ExitCode = 1;
                return;
            }

            if (maxCards < 0)
            {
                Console.Error.WriteLine("--max-cards должен быть неотрицательным");
                invocationContext.ExitCode = 1;
                return;
            }

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                var numbers = (numbersRaw ?? string.Empty)
                    .Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFile?.FullName);
                var importer = provider.GetRequiredService<SozdImporter>();
                var options = new SozdOptions
                {
                    BaseUrl = baseUrl,
                    DelayMs = delayMs,
                    Workers = workers,
                    Resume = resume,
                    MaxCards = maxCards,
                    Numbers = numbers,
                    AllowDisallowedRobots = allowDisallowedRobots,
                };
                var summary = await importer.Import(options, cancellationToken);
                Console.WriteLine($"Импорт официальных признаков завершён: обработано {summary.Processed}, импортировано {summary.Imported}, пропущено {summary.Skipped}, ошибок {summary.Failed}; строк отрасли {summary.Branches}, тематических блоков {summary.ThematicBlocks}, наборов атрибутов {summary.AttributeSets}; код отрасли определён по названию {summary.ResolvedBranches}; длительность {summary.Elapsed:hh\\:mm\\:ss}.");
                invocationContext.ExitCode = summary.Failed == 0 ? 0 : 1;
            }
            catch (OperationCanceledException)
            {
                Console.Error.WriteLine("Импорт официальных признаков прерван. Повторный запуск с --resume пропустит уже импортированные карточки.");
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"Импорт официальных признаков завершился ошибкой: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(importSozdCommand);

        var adminLoginOption = new Option<string>("--login", "Логин администратора") { IsRequired = true };
        var adminNameOption = new Option<string>("--name", "Отображаемое имя") { IsRequired = true };
        var adminEmailOption = new Option<string?>("--email", "Электронная почта (необязательно)");
        var adminPasswordOption = new Option<string?>("--password", "Временный пароль (по умолчанию генерируется случайно)");
        var createAdminCommand = new Command("create-admin", "Создать администратора: временный пароль, смена обязательна при первом входе (Э9)");
        createAdminCommand.AddOption(adminLoginOption);
        createAdminCommand.AddOption(adminNameOption);
        createAdminCommand.AddOption(adminEmailOption);
        createAdminCommand.AddOption(adminPasswordOption);
        createAdminCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var login = invocationContext.ParseResult.GetValueForOption(adminLoginOption)!;
            var name = invocationContext.ParseResult.GetValueForOption(adminNameOption)!;
            var email = invocationContext.ParseResult.GetValueForOption(adminEmailOption);
            var password = invocationContext.ParseResult.GetValueForOption(adminPasswordOption);
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFilePath: null);
                await using var scope = provider.CreateAsyncScope();
                var context = scope.ServiceProvider.GetRequiredService<DumaLensContext>();
                // Наполненная база: миграции могут быть долгими (индексы на больших таблицах) — 30 с по умолчанию не годятся
                context.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));
                await context.Database.MigrateAsync(cancellationToken);
                var userService = scope.ServiceProvider.GetRequiredService<IUserService>();
                var temporaryPassword = password ?? SecurityHelper.GenerateTemporaryPassword();
                var user = await userService.Create(new CreateUserModel
                {
                    Login = login,
                    Name = name,
                    Email = email,
                    Role = "Administrator",
                    Password = temporaryPassword,
                }, cancellationToken);
                Console.WriteLine($"Администратор создан: {user.Login} ({user.Name})");
                Console.WriteLine($"Временный пароль: {temporaryPassword}");
                Console.WriteLine("Смена пароля обязательна при первом входе.");
                invocationContext.ExitCode = 0;
            }
            catch (OperationCanceledException)
            {
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"create-admin: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(createAdminCommand);

        var migrateCommand = new Command("migrate", "Применить миграции EF Core без импорта данных (обновление схемы при выкатке)");
        migrateCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFilePath: null);
                await using var scope = provider.CreateAsyncScope();
                var context = scope.ServiceProvider.GetRequiredService<DumaLensContext>();
                // Наполненная база: индексы на больших таблицах строятся минутами, 30 с по умолчанию не годятся
                context.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));
                var pending = (await context.Database.GetPendingMigrationsAsync(cancellationToken)).ToList();
                Console.WriteLine(pending.Count == 0
                    ? "Незавершённых миграций нет."
                    : $"К применению: {pending.Count} ({string.Join(", ", pending)})");
                await context.Database.MigrateAsync(cancellationToken);
                Console.WriteLine("Схема обновлена.");
                invocationContext.ExitCode = 0;
            }
            catch (OperationCanceledException)
            {
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"migrate: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(migrateCommand);

        var dryRunOption = new Option<bool>("--dry-run", "Только показать совпадения правил и замер точности, без создания привязок");
        var maxBillsOption = new Option<int>("--max-bills", () => 0, "Ограничить число законопроектов (0 — все); для замера точности — 100");
        var resyncOption = new Option<bool>("--resync", "Снять автоматические привязки, у которых не осталось сработавших правил (pending и approved)");
        var recomputeOption = new Option<bool>("--recompute", "Пересчитать уверенность и число правил у существующих pending-привязок (статусы не меняются)");
        var applyTagRulesCommand = new Command("apply-tag-rules", "Применить правила автотегирования к нормализованным заголовкам: pending-привязки (идемпотентно)");
        applyTagRulesCommand.AddOption(dryRunOption);
        applyTagRulesCommand.AddOption(maxBillsOption);
        applyTagRulesCommand.AddOption(resyncOption);
        applyTagRulesCommand.AddOption(recomputeOption);
        applyTagRulesCommand.SetHandler(async invocationContext =>
        {
            var cancellationToken = invocationContext.GetCancellationToken();
            var dryRun = invocationContext.ParseResult.GetValueForOption(dryRunOption);
            var maxBills = invocationContext.ParseResult.GetValueForOption(maxBillsOption);
            var resync = invocationContext.ParseResult.GetValueForOption(resyncOption);
            var recompute = invocationContext.ParseResult.GetValueForOption(recomputeOption);
            var connection = invocationContext.ParseResult.GetValueForOption(connectionOption);

            if (maxBills < 0)
            {
                Console.Error.WriteLine("--max-bills должен быть неотрицательным");
                invocationContext.ExitCode = 1;
                return;
            }

            try
            {
                var connectionString = ImporterHost.ResolveConnectionString(connection);
                await using var provider = ImporterHost.BuildServiceProvider(connectionString, logFilePath: null);
                await using var scope = provider.CreateAsyncScope();
                var context = scope.ServiceProvider.GetRequiredService<DumaLensContext>();
                // Правила читают TagRules/Tags: на пустой базе без миграций команда падала 42P01
                context.Database.SetCommandTimeout(TimeSpan.FromMinutes(30));
                await context.Database.MigrateAsync(cancellationToken);
                var ruleService = scope.ServiceProvider.GetRequiredService<ITagRuleService>();
                var result = await ruleService.Apply(new ApplyTagRulesModel
                {
                    DryRun = dryRun,
                    MaxBills = maxBills,
                    Resync = resync,
                    Recompute = recompute,
                }, null, cancellationToken);
                Console.WriteLine(dryRun
                    ? "Режим замера: привязки не создаются"
                    : "Режим применения: совпадения создают pending-привязки");
                Console.WriteLine($"Законопроектов: {result.BillsScanned}; создано привязок: {result.CreatedBindings}; уже были: {result.SkippedBindings}; ниже порога: {result.BelowThreshold}; снято при resync: {result.ResyncedBindings}; пересчитано: {result.RecomputedBindings}");
                foreach (var tag in result.Tags)
                {
                    Console.WriteLine($"  итог {tag.TagSlug}{(tag.IsExperimental ? " (эксп.)" : string.Empty)}: {tag.Created}");
                }
                foreach (var rule in result.Rules.OrderByDescending(item => item.Matches))
                {
                    Console.WriteLine($"  {rule.TagSlug}: совпадений {rule.Matches}, привязок {rule.Created}");
                    if (rule.Matches == 0)
                    {
                        Console.WriteLine("    правило не сработало — проверьте шаблон и регистр");
                    }

                    foreach (var sample in rule.Samples)
                    {
                        Console.WriteLine($"    · {sample}");
                    }
                }

                invocationContext.ExitCode = 0;
            }
            catch (OperationCanceledException)
            {
                invocationContext.ExitCode = 1;
            }
            catch (DumaLensValidationException exception)
            {
                Console.Error.WriteLine("apply-tag-rules: " + string.Join("; ", exception.Errors.Select(error => error.Message)));
                invocationContext.ExitCode = 1;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine($"apply-tag-rules: {exception}");
                invocationContext.ExitCode = 1;
            }
        });
        root.AddCommand(applyTagRulesCommand);

        return await root.InvokeAsync(args);
    }
}