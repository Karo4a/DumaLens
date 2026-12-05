using DumaLens.Api.Client;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DumaLens.Web.Components.Shared;

/// <summary>
/// Поле выбора отрасли законодательства с поиском по коду и названию
/// </summary>
/// <remarks>
/// Нативное поле ввода вместо select: 534 кода и названия до 151 символа не помещаются
/// в выпадающий список select, а его ширина неуправляема. Панель фиксируется по ширине поля,
/// поиск идёт по подстроке кода и названия, разделы можно сворачивать, состояние фильтра хранится в URL.
/// Пока поле закрыто, оно доступно только для чтения: правка подписи не превращается в поисковый запрос.
/// </remarks>
public partial class BranchPicker : ComponentBase
{
    private readonly string instanceId = Guid.NewGuid().ToString("N")[..8];
    private readonly List<BranchOption> flat = [];
    private readonly Dictionary<string, int> indexes = new(StringComparer.Ordinal);
    private readonly HashSet<string> collapsed = new(StringComparer.Ordinal);
    private ElementReference inputRef;
    private IReadOnlyList<BranchGroup> groups = [];
    private IReadOnlyList<BranchGroup> visible = [];
    private string text = string.Empty;
    private string query = string.Empty;
    private bool open;
    private int active = -1;
    private bool scrollPending;

    /// <summary>
    /// Все коды классификатора
    /// </summary>
    [Parameter]
    public IReadOnlyList<ClassifierSectionApiModel> Codes { get; set; } = [];

    /// <summary>
    /// Текущий код фильтра (пустая строка — отрасль не выбрана)
    /// </summary>
    [Parameter]
    public string Value { get; set; } = string.Empty;

    /// <summary>
    /// Обработчик выбора кода
    /// </summary>
    [Parameter]
    public EventCallback<string> ValueChanged { get; set; }

    /// <summary>
    /// Подпись поля для скринридеров
    /// </summary>
    [Parameter]
    public string Label { get; set; } = "Отрасль законодательства";

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private string ListId => $"bp-list-{instanceId}";

    private string? ActiveId => open && active >= 0 ? OptionId(active) : null;

    /// <inheritdoc/>
    protected override void OnParametersSet()
    {
        groups = BranchOptions.Build(Codes, Value);
        if (!open)
        {
            text = BranchOptions.Display(groups, Value);
            query = string.Empty;
        }
        RefreshVisible();
    }

    /// <inheritdoc/>
    protected override async Task OnAfterRenderAsync(bool firstRender)
    {
        if (!scrollPending)
        {
            return;
        }
        scrollPending = false;
        if (active < 0)
        {
            return;
        }
        try
        {
            await JS.InvokeVoidAsync("dlScrollIntoView", OptionId(active));
        }
        catch (JSException)
        {
            // Прокрутка списка — улучшение; без неё выбор работает
        }
    }

    /// <summary>
    /// Идентификатор пункта списка для aria-activedescendant и прокрутки
    /// </summary>
    private string OptionId(int index) => $"bp-{instanceId}-{index}";

    /// <summary>
    /// Открывает список: поле очищается для ввода запроса, выбранное значение показывается подсказкой
    /// </summary>
    private Task OpenAsync()
    {
        if (open)
        {
            return Task.CompletedTask;
        }
        open = true;
        query = string.Empty;
        text = BranchOptions.Display(groups, Value);
        EnsureGroupExpanded(Value);
        RefreshVisible();
        active = indexes.TryGetValue(Value, out var current) ? current : (flat.Count > 0 ? 0 : -1);
        scrollPending = active >= 0;
        return SelectTextAsync();
    }

    /// <summary>
    /// Выделяет подпись в поле, чтобы первый ввод заменял её целиком
    /// </summary>
    private async Task SelectTextAsync()
    {
        try
        {
            await JS.InvokeVoidAsync("dlSelectText", inputRef);
        }
        catch (JSException)
        {
            // Выделение — улучшение; без него подпись можно затереть вручную
        }
    }

    /// <summary>
    /// Раскрывает раздел, в котором находится текущее значение
    /// </summary>
    private void EnsureGroupExpanded(string value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return;
        }
        var group = groups.FirstOrDefault(item => item.Items.Any(option => option.Code == value));
        if (group != null)
        {
            collapsed.Remove(group.Title);
        }
    }

    /// <summary>
    /// Фильтрует пункты по введённой подстроке
    /// </summary>
    private void OnInput(ChangeEventArgs args)
    {
        text = args.Value?.ToString() ?? string.Empty;
        query = text;
        open = true;
        RefreshVisible();
        active = flat.Count > 0 ? 0 : -1;
        scrollPending = active >= 0;
    }

    /// <summary>
    /// Клавиатура: стрелки, Home/End, Enter, Esc, Tab
    /// </summary>
    private async Task OnKeyDown(KeyboardEventArgs args)
    {
        switch (args.Key)
        {
            case "ArrowDown":
                if (!open)
                {
                    await OpenAsync();
                    return;
                }
                if (flat.Count > 0)
                {
                    active = Math.Min(active + 1, flat.Count - 1);
                    scrollPending = true;
                }
                break;
            case "ArrowUp":
                if (!open)
                {
                    await OpenAsync();
                    return;
                }
                if (flat.Count > 0)
                {
                    active = Math.Max(active - 1, 0);
                    scrollPending = true;
                }
                break;
            case "Home":
                if (open && flat.Count > 0)
                {
                    active = 0;
                    scrollPending = true;
                }
                break;
            case "End":
                if (open && flat.Count > 0)
                {
                    active = flat.Count - 1;
                    scrollPending = true;
                }
                break;
            case "Enter":
                if (open && active >= 0 && active < flat.Count)
                {
                    await ChooseAsync(flat[active]);
                }
                break;
            case "Escape":
            case "Tab":
                await CloseAsync();
                break;
        }
    }

    /// <summary>
    /// Сворачивает или разворачивает раздел
    /// </summary>
    private void ToggleGroup(string title)
    {
        var current = active >= 0 && active < flat.Count ? flat[active].Code : null;
        if (!collapsed.Add(title))
        {
            collapsed.Remove(title);
        }
        RefreshVisible();
        active = current != null && indexes.TryGetValue(current, out var index)
            ? index
            : (flat.Count > 0 ? 0 : -1);
    }

    /// <summary>
    /// Гасит перенос фокуса при нажатии в панели: иначе поле теряет фокус при прокрутке списка
    /// </summary>
    private void OnPanelMouseDown()
    {
    }

    /// <summary>
    /// Применяет выбранный код
    /// </summary>
    private async Task ChooseAsync(BranchOption option)
    {
        open = false;
        query = string.Empty;
        active = -1;
        text = option.Code + BranchOptions.CaptionSeparator + option.Title;
        await ValueChanged.InvokeAsync(option.Code);
    }

    /// <summary>
    /// Сбрасывает выбранную отрасль («Любая»)
    /// </summary>
    private async Task ClearAsync()
    {
        open = false;
        query = string.Empty;
        text = string.Empty;
        active = -1;
        await ValueChanged.InvokeAsync(string.Empty);
    }

    /// <summary>
    /// Закрывает список и восстанавливает подпись выбранного значения
    /// </summary>
    private Task CloseAsync()
    {
        if (!open)
        {
            return Task.CompletedTask;
        }
        open = false;
        query = string.Empty;
        active = -1;
        text = BranchOptions.Display(groups, Value);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Перестраивает видимые группы и плоский список для клавиатуры
    /// </summary>
    /// <remarks>
    /// Без поискового запроса свёрнутые разделы остаются заголовками без пунктов;
    /// при поиске свёрнутость игнорируется, чтобы совпадения не терялись.
    /// </remarks>
    private void RefreshVisible()
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            visible = groups
                .Select(group => new BranchGroup(group.Title, collapsed.Contains(group.Title) ? [] : group.Items))
                .ToList();
        }
        else
        {
            visible = BranchOptions.FilterGroups(groups, query);
        }
        flat.Clear();
        indexes.Clear();
        foreach (var group in visible)
        {
            foreach (var option in group.Items)
            {
                indexes[option.Code] = flat.Count;
                flat.Add(option);
            }
        }
    }
}