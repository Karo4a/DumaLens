using DumaLens.Api.Client;
using DumaLens.Web.Components.Shared;
using DumaLens.Web.Services;
using Microsoft.AspNetCore.Components;

namespace DumaLens.Web.Components.Pages.Moderation;

/// <summary>
/// Качество данных: карантин, голосования без стадии, исправления с откатом
/// </summary>
public partial class Quality : ComponentBase, IDisposable
{
    private const int PageSize = 10;

    [Inject]
    private IModerationClient ModerationClient { get; set; } = default!;

    [Inject]
    private UserState UserState { get; set; } = default!;

    private QualityPageApiModel? data;
    private bool loading = true;
    private bool busy;
    private bool loaded;
    private string? error;
    private string? success;
    private string siteId = string.Empty;
    private string field = "stage";
    private string value = string.Empty;
    private string reason = string.Empty;
    private readonly Dictionary<Guid, string> revertReasons = [];
    private int stagePage = 1;
    private int quarantinePage = 1;
    private int correctionsPage = 1;

    /// <summary>
    /// Канонические стадии для выбора значения исправления
    /// </summary>
    private static readonly IReadOnlyList<(string Token, string Label)> StageOptions =
        Enum.GetValues<VoteStage>()
            .Where(stage => stage != VoteStage.Unknown)
            .Select(stage => (stage.ToString(), UiFormat.StageLabel(stage)))
            .ToList();

    /// <summary>
    /// Загрузка экрана качества при готовности состояния пользователя
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        UserState.OnChange += OnUserStateChanged;
        if (UserState.IsInitialized && UserState.IsModerator)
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
        if (!loaded && UserState.IsInitialized && UserState.IsModerator)
        {
            _ = InvokeAsync(async () =>
            {
                await LoadAsync();
                StateHasChanged();
            });
        }
    }

    private async Task LoadAsync()
    {
        loading = true;
        error = null;
        try
        {
            data = await ModerationClient.GetQualityAsync();
            loaded = true;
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

    private void FillStage(QualityVoteApiModel vote)
    {
        siteId = vote.SiteId.ToString();
        field = "stage";
        value = string.Empty;
        reason = string.Empty;
        success = null;
    }

    private void FillBill(QualityVoteApiModel vote)
    {
        siteId = vote.SiteId.ToString();
        field = "bill";
        value = vote.BillNumber ?? string.Empty;
        reason = string.Empty;
        success = null;
    }

    private void OnFieldChanged() => value = string.Empty;

    private IReadOnlyList<QualityVoteApiModel> StagePageItems => Slice<QualityVoteApiModel>(data?.StageUnknownVotes, stagePage);

    private IReadOnlyList<QuarantineItemApiModel> QuarantinePageItems => Slice<QuarantineItemApiModel>(data?.Quarantine, quarantinePage);

    private IReadOnlyList<CorrectionApiModel> CorrectionsPageItems => Slice<CorrectionApiModel>(data?.Corrections, correctionsPage);

    private void OnStagePageChanged(int page) => stagePage = page;

    private void OnQuarantinePageChanged(int page) => quarantinePage = page;

    private void OnCorrectionsPageChanged(int page) => correctionsPage = page;

    private static IReadOnlyList<T> Slice<T>(ICollection<T>? items, int page)
        => items == null
            ? []
            : items.Skip((page - 1) * PageSize).Take(PageSize).ToList();

    private async Task ApplyAsync()
    {
        busy = true;
        error = null;
        success = null;
        try
        {
            if (!long.TryParse(siteId, out var parsedSiteId) || parsedSiteId <= 0)
            {
                error = "Укажите идентификатор голосования";
                return;
            }

            await ModerationClient.ApplyCorrectionAsync(new ApplyCorrectionRequestApiModel
            {
                SiteId = parsedSiteId,
                Field = field,
                Value = value.Trim(),
                Reason = reason.Trim(),
            });
            success = "Исправление применено";
            value = string.Empty;
            reason = string.Empty;
            await LoadAsync();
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
            busy = false;
        }
    }

    private string RevertReason(CorrectionApiModel correction)
        => revertReasons.TryGetValue(correction.Id, out var text) ? text : string.Empty;

    private void SetRevertReason(CorrectionApiModel correction, string? text)
        => revertReasons[correction.Id] = text ?? string.Empty;

    private async Task RevertAsync(CorrectionApiModel correction)
    {
        var text = RevertReason(correction).Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            error = "Для отката исправления укажите причину";
            return;
        }

        busy = true;
        error = null;
        success = null;
        try
        {
            await ModerationClient.RevertCorrectionAsync(correction.Id, text);
            success = "Исправление откачено";
            await LoadAsync();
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
            busy = false;
        }
    }

    private static string Truncate(string text, int length)
        => text.Length <= length ? text : text[..length] + "…";
}