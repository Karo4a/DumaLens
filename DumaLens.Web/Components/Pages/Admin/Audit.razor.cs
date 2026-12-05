using DumaLens.Api.Client;
using DumaLens.Web.Components.Shared;
using DumaLens.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.JSInterop;

namespace DumaLens.Web.Components.Pages.Admin;

/// <summary>
/// Журнал аудита редакционного слоя (только Администратор): фильтры, страницы, снимки до/после
/// </summary>
public partial class Audit : ComponentBase, IDisposable
{
    private const int PageSize = 50;

    [Inject]
    private IAuditClient AuditClient { get; set; } = default!;

    [Inject]
    private UserState UserState { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private AuditPageApiModel? data;
    private bool loading = true;
    private bool loaded;
    private string? error;
    private int page = 1;
    private string entityType = string.Empty;
    private string action = string.Empty;
    private string fromDate = string.Empty;
    private string toDate = string.Empty;

    /// <summary>
    /// Доступные коды действий для фильтра
    /// </summary>
    private static readonly IReadOnlyList<string> ActionCodes =
    [
        "tag.create",
        "tag.update",
        "tag.merge",
        "tag.archive",
        "tag.approve",
        "tag.reject",
        "tag.attach",
        "tag.rule.create",
        "tag.rule.update",
        "tag.rule.apply",
        "correction.apply",
        "correction.revert",
    ];

    /// <summary>
    /// Загрузка журнала при готовности состояния администратора
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        UserState.OnChange += OnUserStateChanged;
        ParseQuery();
        if (UserState.IsInitialized && UserState.IsAdministrator)
        {
            await LoadAsync();
        }
        else
        {
            loading = false;
        }
    }

    /// <inheritdoc cref="IDisposable.Dispose"/>
    public void Dispose()
        => UserState.OnChange -= OnUserStateChanged;

    private void OnUserStateChanged()
    {
        if (!loaded && UserState.IsInitialized && UserState.IsAdministrator)
        {
            _ = InvokeAsync(async () =>
            {
                await LoadAsync();
                StateHasChanged();
            });
        }
    }

    private void ParseQuery()
    {
        var query = QueryHelpers.ParseQuery(Navigation.ToAbsoluteUri(Navigation.Uri).Query);
        entityType = query.TryGetValue("entityType", out var entityTypeValue) ? entityTypeValue.ToString() : string.Empty;
        action = query.TryGetValue("action", out var actionValue) ? actionValue.ToString() : string.Empty;
        fromDate = query.TryGetValue("from", out var fromValue) ? fromValue.ToString() : string.Empty;
        toDate = query.TryGetValue("to", out var toValue) ? toValue.ToString() : string.Empty;
        page = query.TryGetValue("page", out var pageValue)
               && int.TryParse(pageValue.ToString(), out var pageNumber)
               && pageNumber > 0
            ? pageNumber
            : 1;
    }

    private async Task LoadAsync()
    {
        loading = true;
        error = null;
        try
        {
            data = await AuditClient.GetPageAsync(
                page,
                PageSize,
                NullIfEmpty(entityType),
                NullIfEmpty(action),
                NullIfEmpty(fromDate),
                NullIfEmpty(toDate));
            loaded = true;
            var maxPage = Math.Max(1, (int)Math.Ceiling(data.TotalCount / (double)PageSize));
            if (page > maxPage)
            {
                page = maxPage;
                await LoadAsync();
            }
        }
        catch (ApiException exception)
        {
            error = ApiErrorText.Describe(exception);
        }
        catch (HttpRequestException)
        {
            error = "Api недоступен";
        }
        catch (TaskCanceledException)
        {
            error = "Запрос отменён";
        }
        finally
        {
            loading = false;
        }
    }

    private void OnFromDateChanged(ChangeEventArgs args)
        => fromDate = args.Value?.ToString() ?? string.Empty;

    private void OnToDateChanged(ChangeEventArgs args)
        => toDate = args.Value?.ToString() ?? string.Empty;

    private async Task SearchAsync()
    {
        page = 1;
        await SyncUrlAsync();
        await LoadAsync();
    }

    private async Task ResetAsync()
    {
        entityType = string.Empty;
        action = string.Empty;
        fromDate = string.Empty;
        toDate = string.Empty;
        page = 1;
        await SyncUrlAsync();
        await LoadAsync();
    }

    private async Task GoToPageAsync(int newPage)
    {
        page = newPage;
        await SyncUrlAsync();
        await LoadAsync();
        try
        {
            await JS.InvokeVoidAsync("dlScrollToAnchor", "audit-head");
        }
        catch (InvalidOperationException)
        {
            // prerender/JS недоступен — прокрутка не критична
        }
    }

    private async Task SyncUrlAsync()
    {
        var parameters = new Dictionary<string, string?>();
        if (!string.IsNullOrWhiteSpace(entityType))
        {
            parameters["entityType"] = entityType;
        }
        if (!string.IsNullOrWhiteSpace(action))
        {
            parameters["action"] = action;
        }
        if (!string.IsNullOrWhiteSpace(fromDate))
        {
            parameters["from"] = fromDate;
        }
        if (!string.IsNullOrWhiteSpace(toDate))
        {
            parameters["to"] = toDate;
        }
        if (page > 1)
        {
            parameters["page"] = page.ToString();
        }

        var url = QueryHelpers.AddQueryString(Navigation.ToAbsoluteUri("/admin/audit").ToString(), parameters);
        try
        {
            await JS.InvokeVoidAsync("dlReplaceUrl", url);
        }
        catch (InvalidOperationException)
        {
            // prerender/JS недоступен — URL обновится при следующей навигации
        }
    }

    private static string? NullIfEmpty(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value;
}