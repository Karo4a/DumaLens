using DumaLens.Api.Client;
using DumaLens.Web.Components.Shared;
using Microsoft.AspNetCore.Components;

namespace DumaLens.Web.Components.Pages;

/// <summary>
/// Публичный каталог редакционных тегов: карточки по аспектам, счётчики привязок
/// </summary>
public partial class Tags : ComponentBase
{
    [Inject]
    private ITagsClient TagsClient { get; set; } = default!;

    private IReadOnlyList<TagApiModel> tags = [];
    private bool loading = true;
    private string? error;

    /// <summary>
    /// Загрузка публичного справочника тегов
    /// </summary>
    protected override async Task OnInitializedAsync()
    {
        try
        {
            tags = (await TagsClient.GetAllAsync())
                .OrderBy(tag => AspectOrder(tag.Aspect))
                .ThenBy(tag => tag.Title, StringComparer.CurrentCulture)
                .ToList();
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

    private IEnumerable<IGrouping<string, TagApiModel>> Groups
        => tags.GroupBy(tag => tag.Aspect).OrderBy(group => AspectOrder(group.Key));

    private static int AspectOrder(string aspect)
        => aspect switch
        {
            "instrument" => 0,
            "subject" => 1,
            "direction" => 2,
            _ => 3,
        };

    private static string AspectTitle(string aspect)
        => aspect switch
        {
            "instrument" => "Инструмент политики",
            "subject" => "Предметная область",
            "direction" => "Направление изменения",
            _ => aspect,
        };

    private static string AspectHint(string aspect)
        => aspect switch
        {
            "instrument" => "Что законопроект делает: штрафы, запреты, налоги, субсидии, расходы.",
            "subject" => "Чего касается: ЖКХ, экология, цифровые данные, алкоголь и табак.",
            "direction" => "В какую сторону меняет регулирование: ужесточение или смягчение.",
            _ => string.Empty,
        };
}