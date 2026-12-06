using DumaLens.Api.Client;
using DumaLens.Web.Components.Shared;
using DumaLens.Web.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using System.Globalization;

namespace DumaLens.Web.Components.Pages.Moderation;

/// <summary>
/// Модерация редакционных тегов: каталог, очередь привязок, создание, объединение и архивация
/// </summary>
public partial class Tags : ComponentBase, IDisposable
{
    private const int QueuePageSize = 10;

    [Inject]
    private IModerationClient ModerationClient { get; set; } = default!;

    [Inject]
    private ITagsClient TagsClient { get; set; } = default!;

    [Inject]
    private UserState UserState { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private TagModerationPageApiModel? data;
    private bool loading = true;
    private bool busy;
    private bool loaded;
    private string? error;
    private string? success;
    private TagApiModel? selected;
    private string editTitle = string.Empty;
    private string editDescription = string.Empty;
    private string mergeTargetId = string.Empty;
    private string mergeReason = string.Empty;
    private string archiveReason = string.Empty;
    private string restoreReason = string.Empty;
    private string createSlug = string.Empty;
    private string createTitle = string.Empty;
    private string createAspect = "instrument";
    private string createDescription = string.Empty;
    private bool createExperimental;
    private string? confirmMode;
    private string? modalError;
    private int queuePage = 1;
    private string queueTagId = string.Empty;
    private string queueSource = string.Empty;
    private string queueEntityType = string.Empty;
    private readonly Dictionary<string, string> rejectReasons = [];
    private readonly Dictionary<string, string> rejectErrors = [];
    private readonly Dictionary<string, string> createErrors = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, string> editErrors = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Загрузка справочника при готовности состояния пользователя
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
            var tagId = Guid.TryParse(queueTagId, out var parsedTagId) ? parsedTagId : (Guid?)null;
            data = await ModerationClient.GetTagsAsync(
                queuePage,
                QueuePageSize,
                tagId,
                NullIfEmpty(queueSource),
                NullIfEmpty(queueEntityType),
                null);
            loaded = true;
            var maxPage = Math.Max(1, (int)Math.Ceiling(data.QueueTotalCount / (double)QueuePageSize));
            if (queuePage > maxPage)
            {
                queuePage = maxPage;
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

    private void Select(TagApiModel tag)
    {
        selected = tag;
        editTitle = tag.Title;
        editDescription = tag.Description ?? string.Empty;
        mergeTargetId = string.Empty;
        mergeReason = string.Empty;
        archiveReason = string.Empty;
        confirmMode = null;
        modalError = null;
        editErrors.Clear();
        success = null;
    }

    private async Task CloseSelected()
    {
        var tagId = selected?.Id;
        selected = null;
        confirmMode = null;
        modalError = null;
        editErrors.Clear();
        if (tagId is { } id)
        {
            try
            {
                await JS.InvokeVoidAsync("dlFocus", $"#tag-select-{id}");
            }
            catch (InvalidOperationException)
            {
                // prerender/JS недоступен — фокус не критичен
            }
        }
    }

    private IEnumerable<TagApiModel> MergeTargets
        => data == null
            ? []
            : data.Tags.Where(tag => selected != null && tag.Id != selected.Id && tag.Status == "active");

    private string MergeTargetTitle
        => data?.Tags.FirstOrDefault(tag => tag.Id.ToString() == mergeTargetId)?.Title ?? "—";

    private string RejectReason(TagQueueItemApiModel item)
        => rejectReasons.TryGetValue(Key(item), out var reason) ? reason : string.Empty;

    private void SetRejectReason(TagQueueItemApiModel item, string? reason)
    {
        var key = Key(item);
        rejectReasons[key] = reason ?? string.Empty;
        rejectErrors.Remove(key);
    }

    private static string Key(TagQueueItemApiModel item) => $"{item.TagId}:{item.EntityId}";

    private async Task ApproveAsync(TagQueueItemApiModel item)
    {
        await ExecuteAsync(
            () => ModerationClient.ApproveBindingAsync(new TagBindingDecisionRequestApiModel
            {
                EntityId = item.EntityId,
                EntityType = item.EntityType,
                TagId = item.TagId,
            }),
            $"Привязка «{item.TagTitle}» к объекту подтверждена");
    }

    private async Task RejectAsync(TagQueueItemApiModel item)
    {
        var reason = RejectReason(item).Trim();
        if (string.IsNullOrWhiteSpace(reason))
        {
            rejectErrors[Key(item)] = "Укажите причину отклонения";
            return;
        }

        rejectErrors.Remove(Key(item));
        await ExecuteAsync(
            () => ModerationClient.RejectBindingAsync(new TagBindingDecisionRequestApiModel
            {
                EntityId = item.EntityId,
                EntityType = item.EntityType,
                TagId = item.TagId,
                Reason = reason,
            }),
            $"Привязка «{item.TagTitle}» отклонена");
    }

    private async Task CreateAsync()
    {
        createErrors.Clear();
        if (await ExecuteAsync(
            () => TagsClient.CreateAsync(new CreateTagRequestApiModel
            {
                Slug = createSlug.Trim(),
                Title = createTitle.Trim(),
                Aspect = createAspect,
                Description = string.IsNullOrWhiteSpace(createDescription) ? null : createDescription.Trim(),
                IsExperimental = createExperimental,
            }),
            $"Тег «{createTitle.Trim()}» создан",
            createErrors))
        {
            createSlug = string.Empty;
            createTitle = string.Empty;
            createDescription = string.Empty;
            createExperimental = false;
        }
    }

    private async Task SaveAsync()
    {
        if (selected == null)
        {
            return;
        }

        await ExecuteAsync(
            () => TagsClient.UpdateAsync(selected.Id, new UpdateTagRequestApiModel
            {
                Title = editTitle.Trim(),
                Description = string.IsNullOrWhiteSpace(editDescription) ? null : editDescription.Trim(),
            }),
            "Тег сохранён",
            editErrors,
            modal: true);
    }

    private void BeginMerge()
    {
        modalError = null;
        if (!Guid.TryParse(mergeTargetId, out _))
        {
            modalError = "Выберите целевой тег";
            return;
        }

        if (string.IsNullOrWhiteSpace(mergeReason))
        {
            modalError = "Укажите причину объединения";
            return;
        }

        confirmMode = "merge";
    }

    private void BeginRestore()
    {
        modalError = null;
        if (string.IsNullOrWhiteSpace(restoreReason))
        {
            modalError = "Укажите причину восстановления";
            return;
        }

        confirmMode = "restore";
    }

    private void BeginArchive()
    {
        modalError = null;
        if (string.IsNullOrWhiteSpace(archiveReason))
        {
            modalError = "Укажите причину архивации";
            return;
        }

        confirmMode = "archive";
    }

    private void CancelConfirm()
    {
        confirmMode = null;
        modalError = null;
    }

    private async Task MergeAsync()
    {
        if (selected == null || !Guid.TryParse(mergeTargetId, out var targetId))
        {
            return;
        }

        if (await ExecuteAsync(
            () => TagsClient.MergeAsync(selected.Id, new MergeTagRequestApiModel
            {
                TargetId = targetId,
                Reason = mergeReason.Trim(),
            }),
            "Теги объединены: привязки скопированы, старый тег в статусе merged",
            modal: true))
        {
            await CloseSelected();
        }
    }

    private async Task ArchiveAsync()
    {
        if (selected == null)
        {
            return;
        }

        if (await ExecuteAsync(
            () => TagsClient.ArchiveAsync(selected.Id, new ArchiveTagRequestApiModel
            {
                Reason = archiveReason.Trim(),
            }),
            "Тег архивирован: привязки остались в истории",
            modal: true))
        {
            await CloseSelected();
        }
    }

    private async Task RestoreAsync()
    {
        if (selected == null)
        {
            return;
        }

        if (await ExecuteAsync(
            () => TagsClient.RestoreAsync(selected.Id, new RestoreTagRequestApiModel
            {
                Reason = restoreReason.Trim(),
            }),
            "Тег восстановлен: статус active, привязки и правила действуют",
            modal: true))
        {
            await CloseSelected();
        }
    }

    private async Task OnQueueFilterChanged()
    {
        queuePage = 1;
        await LoadAsync();
    }

    private async Task OnQueuePageChanged(int page)
    {
        queuePage = page;
        await LoadAsync();
        try
        {
            await JS.InvokeVoidAsync("dlScrollToAnchor", "queue-head");
        }
        catch (InvalidOperationException)
        {
            // prerender/JS недоступен — прокрутка не критична
        }
    }

    private async Task<bool> ExecuteAsync(Func<Task> action, string successMessage, IDictionary<string, string>? fieldErrors = null, bool modal = false)
    {
        busy = true;
        error = null;
        if (modal)
        {
            modalError = null;
        }
        success = null;
        if (fieldErrors != null)
        {
            fieldErrors.Clear();
        }
        try
        {
            await action();
            success = successMessage;
            await LoadAsync();
            return true;
        }
        catch (ApiException exception)
        {
            Fail(fieldErrors == null
                ? ApiErrorText.Describe(exception)
                : ApiErrorText.ApplyValidationErrors(exception, fieldErrors), modal);
            return false;
        }
        catch (HttpRequestException)
        {
            Fail("Api недоступен", modal);
            return false;
        }
        catch (TaskCanceledException)
        {
            Fail("Запрос отменён", modal);
            return false;
        }
        finally
        {
            busy = false;
        }
    }

    /// <summary>
    /// Показывает ошибку в модалке (она перекрывает баннер страницы) или в баннере страницы
    /// </summary>
    private void Fail(string? message, bool modal)
    {
        if (message == null)
        {
            return;
        }

        if (modal)
        {
            modalError = message;
        }
        else
        {
            error = message;
        }
    }

    private static string? NullIfEmpty(string value)
        => string.IsNullOrWhiteSpace(value) ? null : value;

    /// <summary>
    /// Извлекает совпавший фрагмент из обоснования правила: «Правило «шаблон»: «фрагмент»»
    /// </summary>
    private static string? MatchToken(string? justification)
    {
        if (string.IsNullOrWhiteSpace(justification))
        {
            return null;
        }

        var end = justification.LastIndexOf('»');
        if (end <= 0)
        {
            return null;
        }

        var start = justification.LastIndexOf('«', end - 1);
        return start >= 0 && end > start + 1 ? justification[(start + 1)..end] : null;
    }

    private static string JustificationLabel(string? justification)
        => MatchToken(justification) is { } token
            ? $"совпадение: «{token}»"
            : string.IsNullOrWhiteSpace(justification) ? "—" : Truncate(justification, 80);

    private static string ConfidenceLabel(TagQueueItemApiModel item)
        => item.Confidence is { } value ? value.ToString("P0", CultureInfo.CurrentCulture) : "—";

    private static string? ConfidenceHint(TagQueueItemApiModel item)
        => item.Confidence is null ? null : $"Правил в доказательстве: {item.EvidenceCount}";

    private static string AspectTitle(string aspect)
        => aspect switch
        {
            "instrument" => "инструмент",
            "subject" => "предмет",
            "direction" => "направление",
            _ => aspect,
        };

    private static string StatusTitle(string status)
        => status switch
        {
            "active" => "действует",
            "merged" => "объединён",
            "archived" => "архив",
            _ => status,
        };

    private static string Truncate(string value, int length)
        => value.Length <= length ? value : value[..length] + "…";
}