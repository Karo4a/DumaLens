using DumaLens.Api.Client;
using DumaLens.Web.Components.Shared;
using DumaLens.Web.Infrastructure;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.JSInterop;
using System.Globalization;
using System.Text.RegularExpressions;

namespace DumaLens.Web.Components.Pages;

/// <summary>
/// Поиск голосований: фильтры и конструктор фракционных условий, состояние в URL
/// </summary>
public partial class Search : ComponentBase, IDisposable
{
    private const int DefaultPageSize = 20;
    private const int SummaryPreviewCount = 6;

    [Inject]
    private IVotesClient Votes { get; set; } = default!;

    [Inject]
    private IFactionsClient Factions { get; set; } = default!;

    [Inject]
    private IConvocationsClient Convocations { get; set; } = default!;

    [Inject]
    private IClassifiersClient Classifiers { get; set; } = default!;

    [Inject]
    private ITagsClient Tags { get; set; } = default!;

    [Inject]
    private NavigationManager Nav { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    [Inject]
    private ExportDownloadStore Downloads { get; set; } = default!;

    private IReadOnlyList<FactionApiModel> factions = [];
    private IReadOnlyList<ConvocationApiModel> convocations = [];
    private IReadOnlyList<ClassifierSectionApiModel> legalBranches = [];
    private IReadOnlyList<ThematicBlockApiModel> thematicBlocks = [];
    private IReadOnlyList<TagApiModel> publicTags = [];
    private List<FactionConditionUi> conditions = [];

    private string q = string.Empty;
    private int? convocation;
    private string dateFrom = string.Empty;
    private string dateTo = string.Empty;
    private string billNumber = string.Empty;
    private string stage = string.Empty;
    private string outcome = string.Empty;
    private string legalBranch = string.Empty;
    private int? thematicBlock;
    private List<string> selectedTags = [];
    private string tagAspect = string.Empty;
    private bool tagsModeAll;
    private bool summaryBranch;
    private string minImportance = string.Empty;
    private string sort = "dateDesc";
    private int page = 1;

    private VoteSearchResultApiModel? result;
    private bool loading = true;
    private string? error;
    private List<string> errorDetails = [];
    private bool exporting;
    private string? warning;
    private bool summaryExpanded;
    private double? pendingCollapseHeight;
    private double pendingCollapseScroll;
    private ScrollMode pendingScroll = ScrollMode.None;
    private double savedScrollY;
    private string? lastUrl;
    private string? pendingUrlCleanup;
    private int searchSequence;

    /// <summary>
    /// Загрузка справочников для фильтров и подписка на смену URL
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        Nav.LocationChanged += OnLocationChanged;
        try
        {
            factions = (await Factions.GetAllAsync()).OrderBy(f => UiFormat.FactionSortKey(f.Code)).ToList();
        }
        catch (ApiException)
        {
            factions = [];
        }
        catch (HttpRequestException)
        {
            factions = [];
        }
        catch (TaskCanceledException)
        {
            factions = [];
        }

        try
        {
            convocations = (await Convocations.GetAllAsync()).OrderByDescending(c => c.Number).ToList();
        }
        catch (ApiException)
        {
            convocations = [];
        }
        catch (HttpRequestException)
        {
            convocations = [];
        }
        catch (TaskCanceledException)
        {
            convocations = [];
        }

        try
        {
            var catalog = await Classifiers.GetCatalogAsync();
            legalBranches = catalog.LegalBranches.ToList();
            thematicBlocks = catalog.ThematicBlocks.ToList();
        }
        catch (ApiException)
        {
            legalBranches = [];
            thematicBlocks = [];
        }
        catch (HttpRequestException)
        {
            legalBranches = [];
            thematicBlocks = [];
        }
        catch (TaskCanceledException)
        {
            legalBranches = [];
            thematicBlocks = [];
        }

        try
        {
            publicTags = (await Tags.GetAllAsync()).OrderBy(tag => tag.Title, StringComparer.CurrentCulture).ToList();
        }
        catch (ApiException)
        {
            publicTags = [];
        }
        catch (HttpRequestException)
        {
            publicTags = [];
        }
        catch (TaskCanceledException)
        {
            publicTags = [];
        }
    }

    /// <summary>
    /// Разбор состояния фильтров из URL и выполнение поиска
    /// </summary>
    protected override async Task OnParametersSetAsync()
    {
        await ProcessCurrentUrl();
    }

    /// <summary>
    /// Смена URL (пагинация, «Найти», сортировка): повторный поиск и перерисовка.
    /// OnParametersSetAsync не срабатывает при смене только строки запроса, поэтому нужна подписка.
    /// </summary>
    private async void OnLocationChanged(object? sender, LocationChangedEventArgs e)
    {
        // Обработчик срабатывает на любую навигацию, включая уход со страницы — чужие URL не обрабатываем
        if (Nav.ToAbsoluteUri(e.Location).AbsolutePath != "/search")
        {
            return;
        }

        await ProcessCurrentUrl();
        StateHasChanged();
    }

    /// <summary>
    /// Обработка текущего URL с защитой от повторного запуска для того же адреса
    /// </summary>
    private async Task ProcessCurrentUrl()
    {
        var url = Nav.Uri;
        if (url == lastUrl)
        {
            return;
        }

        lastUrl = url;
        ParseUrl();
        await RunSearch();
    }

    /// <summary>
    /// Отписка от смены URL
    /// </summary>
    public void Dispose()
    {
        Nav.LocationChanged -= OnLocationChanged;
    }

    /// <summary>
    /// Перерисовка заполнения слайдеров после рендера
    /// </summary>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        await JS.InvokeVoidAsync("dlPaintSliders");
        if (pendingUrlCleanup is { } cleanedUrl)
        {
            pendingUrlCleanup = null;
            try
            {
                await JS.InvokeVoidAsync("dlReplaceUrl", cleanedUrl);
            }
            catch (JSException)
            {
                // Адрес — улучшение: фильтр всё равно не применён, предупреждение показано
            }
        }

        await ApplyPendingScrollAsync();
        await CompensateCollapseAsync();
    }

    /// <summary>
    /// Пагинация: к началу списка; поиск и сброс фильтров: на прежнем месте
    /// </summary>
    private async Task ApplyPendingScrollAsync()
    {
        if (pendingScroll == ScrollMode.None || loading || result == null)
        {
            return;
        }
        var mode = pendingScroll;
        pendingScroll = ScrollMode.None;
        try
        {
            if (mode == ScrollMode.Results)
            {
                await JS.InvokeVoidAsync("dlScrollToAnchor", "results-head");
            }
            else
            {
                await JS.InvokeVoidAsync("dlSetScrollY", savedScrollY);
            }
        }
        catch (JSException)
        {
            // Прокрутка — улучшение; без неё страница останется на текущем месте
        }
    }

    /// <summary>
    /// Компенсация прыжка после свёртывания сводки, если блок выше вьюпорта
    /// </summary>
    private async Task CompensateCollapseAsync()
    {
        if (pendingCollapseHeight is not { } height)
        {
            return;
        }
        pendingCollapseHeight = null;
        try
        {
            await JS.InvokeVoidAsync("dlCollapseDelta", "summary-block", height, pendingCollapseScroll);
        }
        catch (JSException)
        {
            // Компенсация — улучшение; без неё контент просто сдвинется вверх
        }
    }

    private async Task ApplySearch()
    {
        if (!ValidateMinImportance())
        {
            return;
        }
        page = 1;
        await PrepareScrollAsync(ScrollMode.Preserve);
        Nav.NavigateTo(BuildUrl());
    }

    private async Task ResetFilters()
    {
        q = string.Empty;
        convocation = null;
        dateFrom = string.Empty;
        dateTo = string.Empty;
        billNumber = string.Empty;
        stage = string.Empty;
        outcome = string.Empty;
        legalBranch = string.Empty;
        thematicBlock = null;
        selectedTags = [];
        tagAspect = string.Empty;
        tagsModeAll = false;
        summaryBranch = false;
        minImportance = string.Empty;
        sort = "dateDesc";
        page = 1;
        conditions = [];
        await PrepareScrollAsync(ScrollMode.Preserve);
        Nav.NavigateTo("/search");
    }

    /// <summary>
    /// Клик по разделу сводки добавляет фильтр по отрасли, сохраняя остальные условия
    /// </summary>
    private async Task FilterByBranch(string topCode)
    {
        legalBranch = topCode + ".000.000";
        page = 1;
        await PrepareScrollAsync(ScrollMode.Preserve);
        Nav.NavigateTo(BuildUrl());
    }

    private async Task OnPageChanged(int newPage)
    {
        page = newPage;
        pendingScroll = ScrollMode.Results;
        Nav.NavigateTo(BuildUrl());
        await Task.CompletedTask;
    }

    private async Task RunSearch()
    {
        if (!ValidateMinImportance())
        {
            return;
        }
        var sequence = ++searchSequence;
        loading = true;
        error = null;
        errorDetails = [];
        try
        {
            var requestConditions = conditions
                .Select(c => new FactionConditionRequestApiModel
                {
                    Faction = c.Faction,
                    Result = c.Result,
                    Operator = c.Operator,
                    Threshold = c.Threshold,
                    Basis = c.Basis,
                })
                .ToList();

            var response = await Votes.SearchWithConditionsAsync(
                NullIfEmpty(q),
                convocation,
                ParseDate(dateFrom),
                ParseDate(dateTo),
                NullIfEmpty(billNumber),
                NullIfEmpty(stage),
                NullIfEmpty(outcome),
                NullIfEmpty(legalBranch),
                thematicBlock,
                selectedTags.Count > 0 ? selectedTags : null,
                tagsModeAll ? "all" : null,
                // API: tagAspect без tags — 422; пустой фильтр не отправляем вовсе
                selectedTags.Count > 0 ? NullIfEmpty(tagAspect) : null,
                summaryBranch ? "legalBranch" : null,
                ParseMinImportance(),
                sort,
                page,
                DefaultPageSize,
                requestConditions.Count > 0 ? requestConditions : null);

            // Ответ устаревшего запроса (быстрая смена страницы/сортировки) не перезаписывает свежий
            if (sequence == searchSequence)
            {
                result = response;
            }
        }
        catch (ApiException<ApiValidationExceptionDetail> ex)
        {
            if (sequence == searchSequence)
            {
                result = null;
                error = "Проверьте параметры поиска";
                errorDetails = ex.Result?.Errors?.Select(item => item.Message).ToList() ?? [];
            }
        }
        catch (ApiException ex)
        {
            if (sequence == searchSequence)
            {
                result = null;
                error = "Не удалось выполнить поиск";
                errorDetails = [$"Код ответа сервиса: {ex.StatusCode}."];
            }
        }
        catch (HttpRequestException)
        {
            if (sequence == searchSequence)
            {
                result = null;
                error = "Сервис поиска недоступен.";
            }
        }
        catch (TaskCanceledException)
        {
            if (sequence == searchSequence)
            {
                result = null;
                error = "Сервис поиска недоступен.";
            }
        }
        finally
        {
            if (sequence == searchSequence)
            {
                loading = false;
            }
        }
    }

    /// <summary>
    /// Экспорт текущей выборки в CSV/JSON (фракционные условия передаются индексно, как в поиске)
    /// </summary>
    /// <remarks>
    /// Файл пишется во временный файл на диске, браузер забирает его по одноразовой ссылке:
    /// выборка на 10 000 строк (десятки мегабайт) не проходит через цепь SignalR и не занимает память процесса Web.
    /// </remarks>
    private async Task ExportAsync(string format)
    {
        if (exporting || !ValidateMinImportance())
        {
            return;
        }

        error = null;
        errorDetails = [];
        exporting = true;
        // Обработчик рисуется только по завершении: состояние «Готовим файл…» нужно показать сразу
        StateHasChanged();
        try
        {
            var requestConditions = conditions
                .Select(c => new FactionConditionRequestApiModel
                {
                    Faction = c.Faction,
                    Result = c.Result,
                    Operator = c.Operator,
                    Threshold = c.Threshold,
                    Basis = c.Basis,
                })
                .ToList();
            await using var writer = Downloads.CreateWriter();
            var file = await Votes.ExportWithConditionsToStreamAsync(
                NullIfEmpty(q),
                convocation,
                ParseDate(dateFrom),
                ParseDate(dateTo),
                NullIfEmpty(billNumber),
                NullIfEmpty(stage),
                NullIfEmpty(outcome),
                NullIfEmpty(legalBranch),
                thematicBlock,
                selectedTags.Count > 0 ? selectedTags : null,
                tagsModeAll ? "all" : null,
                selectedTags.Count > 0 ? NullIfEmpty(tagAspect) : null,
                summaryBranch ? "legalBranch" : null,
                ParseMinImportance(),
                sort,
                requestConditions.Count > 0 ? requestConditions : null,
                format,
                writer.Stream);
            var key = writer.Publish(file.FileName, file.ContentType);
            // Ссылка строится от BaseUri: приложение может стоять под префиксом пути
            await JS.InvokeVoidAsync("dlDownloadUrl", Nav.ToAbsoluteUri("downloads/" + key).ToString());
        }
        catch (ApiException<ApiValidationExceptionDetail> ex)
        {
            error = "Экспорт невозможен";
            errorDetails = ex.Result?.Errors?.Select(item => item.Message).ToList() ?? [];
        }
        catch (ApiException ex)
        {
            error = ApiErrorText.Describe(ex);
        }
        catch (IOException)
        {
            error = "Не удалось получить файл экспорта.";
        }
        catch (HttpRequestException)
        {
            error = "Сервис поиска недоступен.";
        }
        catch (TaskCanceledException)
        {
            error = "Сервис поиска недоступен.";
        }
        catch (JSException)
        {
            error = "Не удалось начать скачивание файла. Обновите страницу и повторите экспорт.";
        }
        finally
        {
            exporting = false;
            StateHasChanged();
        }
    }

    /// <summary>
    /// Включает или выключает тег в фильтре (не более десяти, как в контракте API)
    /// </summary>
    private void ToggleTag(string slug, ChangeEventArgs args)
    {
        if (args.Value is true)
        {
            if (!selectedTags.Contains(slug) && selectedTags.Count < 10)
            {
                selectedTags.Add(slug);
            }
        }
        else
        {
            selectedTags.Remove(slug);
        }
    }

    private void ParseUrl()
    {
        var uri = Nav.ToAbsoluteUri(Nav.Uri);
        var query = QueryHelpers.ParseQuery(uri.Query);
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var kv in query)
        {
            map[kv.Key] = kv.Value.ToString();
        }

        warning = null;
        q = Get(map, "q");
        convocation = int.TryParse(Get(map, "convocation"), out var conv) ? conv : null;
        dateFrom = Get(map, "dateFrom");
        dateTo = Get(map, "dateTo");
        billNumber = Get(map, "billNumber");
        stage = Get(map, "stage");
        outcome = Get(map, "outcome");
        legalBranch = Get(map, "legalBranch");
        thematicBlock = int.TryParse(Get(map, "thematicBlock"), CultureInfo.InvariantCulture, out var topic) ? topic : null;
        selectedTags = query.TryGetValue("tags", out var tagValues)
            ? tagValues
                .Where(slug => !string.IsNullOrWhiteSpace(slug))
                .Select(slug => slug!.Trim())
                .Distinct(StringComparer.Ordinal)
                .Take(10)
                .ToList()
            : [];
        tagAspect = selectedTags.Count == 0 ? string.Empty : Get(map, "tagAspect");
        if (selectedTags.Count == 0 && !string.IsNullOrEmpty(Get(map, "tagAspect")))
        {
            warning ??= "Аспект тегов учитывается только с выбранными тегами — фильтр по аспекту не применён.";
        }

        tagsModeAll = string.Equals(Get(map, "tagsMode"), "all", StringComparison.OrdinalIgnoreCase);
        summaryBranch = string.Equals(Get(map, "summary"), "legalBranch", StringComparison.OrdinalIgnoreCase);
        minImportance = Get(map, "minExpertImportance");
        if (!string.IsNullOrWhiteSpace(minImportance)
            && (!double.TryParse(minImportance.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var importance)
                || importance < 0 || importance > 10))
        {
            minImportance = string.Empty;
            warning ??= "Минимальная важность должна быть числом от 0 до 10 — фильтр не применён.";
            pendingUrlCleanup ??= StripUrlParameter("minExpertImportance");
        }
        sort = string.IsNullOrEmpty(Get(map, "sort")) ? "dateDesc" : Get(map, "sort");
        // Сортировка по релевантности без текста — невалидное состояние из ссылки: откатываемся на дату
        if (sort == "relevance" && string.IsNullOrWhiteSpace(q))
        {
            sort = "dateDesc";
            warning = "Сортировка по релевантности доступна только с текстовым запросом — показана сортировка по дате.";
            pendingUrlCleanup ??= StripUrlParameter("sort");
        }
        page = int.TryParse(Get(map, "page"), out var p) && p > 0 ? p : 1;

        var parsed = new Dictionary<int, FactionConditionUi>();
        foreach (var kv in query)
        {
            var match = Regex.Match(kv.Key, @"^factionConditions\[(\d+)\]\.(\w+)$", RegexOptions.IgnoreCase);
            if (!match.Success)
            {
                continue;
            }

            // Индекс из URL может переполнить int — крафтовая ссылка не должна ронять пререндер
            if (!int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var index))
            {
                continue;
            }

            // Лимит API — лишние условия не парсим (защита от гигантских URL)
            if (parsed.Count >= ConditionBuilder.MaxConditions && !parsed.ContainsKey(index))
            {
                continue;
            }

            if (!parsed.TryGetValue(index, out var condition))
            {
                condition = new FactionConditionUi();
                parsed[index] = condition;
            }

            var value = kv.Value.ToString();
            switch (match.Groups[2].Value.ToLowerInvariant())
            {
                case "faction":
                    condition.Faction = value;
                    break;
                case "result":
                    condition.Result = value;
                    break;
                case "operator":
                    condition.Operator = value;
                    break;
                case "threshold":
                    if (double.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var threshold))
                    {
                        condition.Threshold = threshold;
                    }

                    break;
                case "basis":
                    condition.Basis = value;
                    break;
            }
        }

        conditions = parsed.OrderBy(kv => kv.Key).Select(kv => kv.Value).ToList();
    }

    private string BuildUrl()
    {
        var parameters = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(q))
        {
            parameters["q"] = q.Trim();
        }

        if (convocation.HasValue)
        {
            parameters["convocation"] = convocation.Value.ToString(CultureInfo.InvariantCulture);
        }

        if (!string.IsNullOrEmpty(dateFrom))
        {
            parameters["dateFrom"] = dateFrom;
        }

        if (!string.IsNullOrEmpty(dateTo))
        {
            parameters["dateTo"] = dateTo;
        }

        if (!string.IsNullOrWhiteSpace(billNumber))
        {
            parameters["billNumber"] = billNumber.Trim();
        }

        if (!string.IsNullOrEmpty(stage))
        {
            parameters["stage"] = stage;
        }

        if (!string.IsNullOrEmpty(outcome))
        {
            parameters["outcome"] = outcome;
        }

        if (!string.IsNullOrEmpty(legalBranch))
        {
            parameters["legalBranch"] = legalBranch;
        }

        if (thematicBlock.HasValue)
        {
            parameters["thematicBlock"] = thematicBlock.Value.ToString(CultureInfo.InvariantCulture);
        }

        if (!string.IsNullOrEmpty(tagAspect) && selectedTags.Count > 0)
        {
            parameters["tagAspect"] = tagAspect;
        }

        if (tagsModeAll)
        {
            parameters["tagsMode"] = "all";
        }

        if (summaryBranch)
        {
            parameters["summary"] = "legalBranch";
        }

        if (ParseMinImportance() is { } minExpertImportance)
        {
            parameters["minExpertImportance"] = minExpertImportance.ToString(CultureInfo.InvariantCulture);
        }

        if (sort != "dateDesc")
        {
            parameters["sort"] = sort;
        }

        if (page > 1)
        {
            parameters["page"] = page.ToString(CultureInfo.InvariantCulture);
        }

        for (var i = 0; i < conditions.Count; i++)
        {
            var c = conditions[i];
            var prefix = "factionConditions[" + i.ToString(CultureInfo.InvariantCulture) + "].";
            parameters[prefix + "faction"] = c.Faction;
            parameters[prefix + "result"] = c.Result;
            parameters[prefix + "operator"] = c.Operator;
            parameters[prefix + "threshold"] = c.Threshold.ToString(CultureInfo.InvariantCulture);
            parameters[prefix + "basis"] = c.Basis;
        }

        var pairs = new List<KeyValuePair<string, string?>>(parameters);
        foreach (var tag in selectedTags)
        {
            pairs.Add(new KeyValuePair<string, string?>("tags", tag));
        }

        return QueryHelpers.AddQueryString("/search", pairs);
    }

    /// <summary>
    /// Адрес без одного параметра: самоисправленная ссылка не должна тащить невалидное значение
    /// </summary>
    private string StripUrlParameter(string name)
    {
        var uri = Nav.ToAbsoluteUri(Nav.Uri);
        var query = QueryHelpers.ParseQuery(uri.Query);
        var pairs = new List<KeyValuePair<string, string?>>();
        foreach (var pair in query)
        {
            if (string.Equals(pair.Key, name, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            if (pair.Value.Count == 0)
            {
                pairs.Add(new KeyValuePair<string, string?>(pair.Key, string.Empty));
                continue;
            }

            foreach (var value in pair.Value)
            {
                pairs.Add(new KeyValuePair<string, string?>(pair.Key, value));
            }
        }

        return QueryHelpers.AddQueryString(uri.AbsolutePath, pairs);
    }

    /// <summary>
    /// Запрошенная страница вне выдачи: результатов нет, но всего их больше нуля
    /// </summary>
    private bool PageOutOfRange => result != null && page > 1 && result.Items.Count == 0 && result.TotalCount > 0;

    /// <summary>
    /// Номер последней страницы текущей выдачи
    /// </summary>
    private int LastPage => result == null || result.PageSize <= 0
        ? 1
        : Math.Max(1, (result.TotalCount + result.PageSize - 1) / result.PageSize);

    /// <summary>
    /// Готовит режим прокрутки перед навигацией: сохранить позицию или перейти к началу списка
    /// </summary>
    private async Task PrepareScrollAsync(ScrollMode mode)
    {
        pendingScroll = mode;
        if (mode != ScrollMode.Preserve)
        {
            return;
        }
        try
        {
            savedScrollY = await JS.InvokeAsync<double>("dlGetScrollY");
        }
        catch (JSException)
        {
            pendingScroll = ScrollMode.None;
        }
    }

    /// <summary>
    /// Разворачивает или сворачивает сводку по разделам
    /// </summary>
    private async Task ToggleSummaryAsync()
    {
        if (summaryExpanded)
        {
            try
            {
                var bottom = await JS.InvokeAsync<double>("dlBlockBottom", "summary-block");
                var height = await JS.InvokeAsync<double>("dlBlockHeight", "summary-block");
                if (bottom <= 0)
                {
                    pendingCollapseHeight = height;
                    pendingCollapseScroll = await JS.InvokeAsync<double>("dlGetScrollY");
                }
            }
            catch (JSException)
            {
                pendingCollapseHeight = null;
            }
        }
        summaryExpanded = !summaryExpanded;
    }

    /// <summary>
    /// Чипы сводки: в свёрнутом виде — топ по убыванию количества
    /// </summary>
    private IEnumerable<VoteBranchSummaryApiModel> VisibleBranches =>
        summaryExpanded || result?.BranchSummary == null
            ? result?.BranchSummary ?? []
            : result.BranchSummary.Take(SummaryPreviewCount);

    /// <summary>
    /// В сводке больше разделов, чем помещается в превью
    /// </summary>
    private bool SummaryHasMore =>
        result?.BranchSummary != null && result.BranchSummary.Count > SummaryPreviewCount;

    /// <summary>
    /// Сколько разделов скрыто в свёрнутом виде
    /// </summary>
    private int HiddenBranchesCount =>
        result?.BranchSummary == null || summaryExpanded
            ? 0
            : Math.Max(0, result.BranchSummary.Count - SummaryPreviewCount);

    /// <summary>
    /// Пояснение к сводке: скрыто в свёрнутом виде, если есть что разворачивать
    /// </summary>
    private bool ShowSummaryNote => summaryExpanded || HiddenBranchesCount == 0;

    /// <summary>
    /// Режим прокрутки после навигации
    /// </summary>
    private enum ScrollMode
    {
        /// <summary>Не трогать прокрутку</summary>
        None,

        /// <summary>Сохранить позицию (поиск, сброс фильтров)</summary>
        Preserve,

        /// <summary>К началу списка результатов (пагинация)</summary>
        Results,
    }

    /// <summary>
    /// Переход к первой странице выдачи
    /// </summary>
    /// <summary>
    /// Enter в строке запроса запускает поиск: форма заменена контейнером ради комбобокса отраслей
    /// </summary>
    private async Task OnQueryKeyDown(KeyboardEventArgs args)
    {
        if (args.Key == "Enter")
        {
            await ApplySearch();
        }
    }

    private void GoToFirstPage()
    {
        page = 1;
        Nav.NavigateTo(BuildUrl());
    }

    /// <summary>
    /// Минимальная экспертная важность из фильтра (0–10); null — фильтр не задан
    /// </summary>
    private double? ParseMinImportance()
        => double.TryParse(minImportance.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            && value >= 0 && value <= 10
            ? value
            : null;

    /// <summary>
    /// Проверяет поле минимальной важности перед поиском и экспортом; пустое значение допустимо
    /// </summary>
    private bool ValidateMinImportance()
    {
        if (string.IsNullOrWhiteSpace(minImportance) || ParseMinImportance() is not null)
        {
            return true;
        }
        warning = "Минимальная важность должна быть числом от 0 до 10 — фильтр не применён.";
        return false;
    }

    /// <summary>
    /// Ссылка сохранения текущего поиска в личном рабочем месте
    /// </summary>
    private string BuildSaveQueryUrl()
        => "/me/queries?query=" + Uri.EscapeDataString(BuildUrl());

    /// <summary>
    /// Переход к сохранению текущего поиска без полной перезагрузки страницы
    /// </summary>
    private void SaveQuery() => Nav.NavigateTo(BuildSaveQueryUrl());

    private static string Get(Dictionary<string, string> map, string key)
    {
        return map.TryGetValue(key, out var value) ? value : string.Empty;
    }

    private static string? NullIfEmpty(string value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static DateTimeOffset? ParseDate(string value)
    {
        return DateOnly.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)
            ? new DateTimeOffset(date.ToDateTime(TimeOnly.MinValue))
            : null;
    }
    /// <summary>
    /// Строка активных фильтров для бумажной версии: на печати форма скрыта, а условия запроса нужны
    /// </summary>
    private string PrintFilterSummary()
    {
        var text = SearchQueryText.Describe(
            BuildUrl(),
            ToDictionary(legalBranches, branch => branch.Code, branch => $"{branch.Code} — {branch.Title}"),
            ToDictionary(thematicBlocks, block => block.Id, block => block.Name),
            ToDictionary(publicTags, tag => tag.Slug, tag => tag.Title),
            ToDictionary(factions, faction => faction.Code, faction => faction.Title));
        return "Фильтры: " + text + ".";
    }

    /// <summary>
    /// Справочник подписей по ключу без исключения на повторах (данные приходят из Api)
    /// </summary>
    private static IReadOnlyDictionary<TKey, string> ToDictionary<TItem, TKey>(IEnumerable<TItem> items, Func<TItem, TKey> key, Func<TItem, string> value)
        where TKey : notnull
    {
        var result = new Dictionary<TKey, string>();
        foreach (var item in items)
        {
            result[key(item)] = value(item);
        }

        return result;
    }
}