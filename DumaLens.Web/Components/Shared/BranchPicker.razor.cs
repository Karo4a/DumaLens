using DumaLens.Api.Client;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.JSInterop;

namespace DumaLens.Web.Components.Shared;

/// <summary>
/// Поле выбора отрасли законодательства с поиском по коду и названию
/// </summary>
/// <remarks>
/// Нативное поле ввода вместо select: 1169 кодов и названия до 151 символа не помещаются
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
    private bool defaultCollapseApplied;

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
        ApplyDefaultCollapse();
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
                    if (!(active >= flat.Count - 1 && ExpandAdjacentSection(1)))
                    {
                        active = Math.Min(active + 1, flat.Count - 1);
                    }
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
                    if (!(active <= 0 && ExpandAdjacentSection(-1)))
                    {
                        active = Math.Max(active - 1, 0);
                    }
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

    /// <summary>
    /// Сворачивает все разделы, кроме первого, при первом заполнении справочника
    /// </summary>
    /// <remarks>
    /// Развёрнутый справочник — 1169 пунктов: первое открытие рисовало их все и занимало ~330 мс.
    /// Раздел выбранной отрасли раскрывает <see cref="OpenAsync"/>, при поиске свёрнутость
    /// игнорируется, так что совпадения из свёрнутых разделов всё равно видны
    /// </remarks>
    private void ApplyDefaultCollapse()
    {
        if (defaultCollapseApplied || groups.Count == 0)
        {
            return;
        }
        collapsed.Clear();
        foreach (var group in groups.Skip(1))
        {
            collapsed.Add(group.Title);
        }
        defaultCollapseApplied = true;
    }

    /// <summary>
    /// Раскрывает ближайший свёрнутый раздел в заданном направлении и переносит выделение
    /// на его первый (direction = 1) или последний (direction = -1) пункт
    /// </summary>
    /// <remarks>
    /// Без этого свёрнутые по умолчанию разделы были бы недоступны со стрелок:
    /// плоский список строится только из пунктов раскрытых разделов
    /// </remarks>
    private bool ExpandAdjacentSection(int direction)
    {
        if (active < 0 || active >= flat.Count)
        {
            return false;
        }
        var currentCode = flat[active].Code;
        var currentGroup = FindGroupIndex(currentCode);
        if (currentGroup < 0)
        {
            return false;
        }
        for (var index = currentGroup + direction; index >= 0 && index < groups.Count; index += direction)
        {
            if (!collapsed.Contains(groups[index].Title))
            {
                continue;
            }
            collapsed.Remove(groups[index].Title);
            RefreshVisible();
            if (!indexes.TryGetValue(currentCode, out var position))
            {
                return false;
            }
            active = Math.Clamp(position + direction, 0, flat.Count - 1);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Номер группы, в которой находится пункт с указанным кодом; -1, если не найден
    /// </summary>
    private int FindGroupIndex(string code)
    {
        for (var index = 0; index < groups.Count; index++)
        {
            if (groups[index].Items.Any(option => option.Code == code))
            {
                return index;
            }
        }
        return -1;
    }
}