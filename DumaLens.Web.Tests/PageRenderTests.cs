using DumaLens.Api.Client;
using FluentAssertions;
using Moq;
using System.Net;
using Xunit;

namespace DumaLens.Web.Tests;

/// <summary>
/// Интеграционные тесты рендера страниц Web-хоста (данные через моки клиентов Api)
/// </summary>
public class PageRenderTests
{
    private static async Task<string> GetHtml(WebTestFactory factory, string url)
    {
        var response = await factory.CreateClient().GetAsync(url);
        var html = await response.Content.ReadAsStringAsync();
        response.IsSuccessStatusCode.Should().BeTrue($"HTTP {(int)response.StatusCode} для {url}: {html}");
        return WebUtility.HtmlDecode(html);
    }

    private static void SetupReferences(WebTestFactory factory)
    {
        factory.Factions.Setup(f => f.GetAllAsync()).ReturnsAsync(TestData.Factions());
        factory.Convocations.Setup(c => c.GetAllAsync()).ReturnsAsync(TestData.Convocations());
        factory.Classifiers.Setup(c => c.GetCatalogAsync()).ReturnsAsync(TestData.ClassifierCatalog());
    }

    private static void SetupSearch(WebTestFactory factory)
    {
        factory.Votes
            .Setup(v => v.SearchWithConditionsAsync(
                It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset?>(), It.IsAny<DateTimeOffset?>(),
                It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<IEnumerable<string>?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<double?>(), It.IsAny<string?>(),
                It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<IEnumerable<FactionConditionRequestApiModel>?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(TestData.SearchResultS2());
    }

    [Fact]
    public async Task Home_RendersOverviewAndExamples()
    {
        using var factory = new WebTestFactory();
        factory.Stats.Setup(s => s.GetOverviewAsync()).ReturnsAsync(TestData.Overview());
        factory.Convocations.Setup(c => c.GetAllAsync()).ReturnsAsync(TestData.Convocations());

        var html = await GetHtml(factory, "/");

        html.Should().Contain("DumaLens");
        html.Should().Contain("102");
        html.Should().Contain("Голосований");
        html.Should().Contain("VIII созыв");
        html.Should().Contain("S2");
    }

    [Fact]
    public async Task Search_S2_PassesFactionConditionsToClient()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);

        var url = "/search?factionConditions%5B0%5D.faction=NL&factionConditions%5B0%5D.result=accept&factionConditions%5B0%5D.operator=gte&factionConditions%5B0%5D.threshold=70&factionConditions%5B0%5D.basis=members"
            + "&factionConditions%5B1%5D.faction=KPRF&factionConditions%5B1%5D.result=decline&factionConditions%5B1%5D.operator=gte&factionConditions%5B1%5D.threshold=50&factionConditions%5B1%5D.basis=members";
        var html = await GetHtml(factory, url);

        html.Should().Contain("увеличения штрафов");
        html.Should().Contain("223");
        factory.Votes.Verify(v => v.SearchWithConditionsAsync(
            It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset?>(), It.IsAny<DateTimeOffset?>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<IEnumerable<string>?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<double?>(), It.IsAny<string?>(),
            It.IsAny<int?>(), It.IsAny<int?>(),
            It.Is<IEnumerable<FactionConditionRequestApiModel>?>(c => c != null && MatchesS2(c)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Search_S1_PassesTextQueryAndConvocation()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);

        var url = "/search?q=" + Uri.EscapeDataString("алкоголь") + "&convocation=8";
        var html = await GetHtml(factory, url);

        html.Should().Contain("Найдено");
        factory.Votes.Verify(v => v.SearchWithConditionsAsync(
            "алкоголь", 8, null, null, null, null, null, null, null, null, null, null, null, null, "dateDesc", 1, 20, null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Search_RendersBranchPickerWithSearch()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);

        var html = await GetHtml(factory, "/search");

        html.Should().Contain("branch-picker");
        html.Should().Contain("role=\"combobox\"");
        html.Should().Contain("Отрасль законодательства");
    }

    [Fact]
    public async Task VoteCard_RendersMatrixAndDeputies()
    {
        using var factory = new WebTestFactory();
        factory.Votes.Setup(v => v.GetDetailsAsync(126282)).ReturnsAsync(TestData.VoteDetails126282());

        var html = await GetHtml(factory, "/votes/126282");

        html.Should().Contain("500091-8");
        html.Should().Contain("Депутаты по фракциям");
        html.Should().Contain("Единая Россия");
        html.Should().Contain("1 за");
        html.Should().Contain("89,2%");
    }

    [Fact]
    public async Task VoteCard_NotFound_RendersError()
    {
        using var factory = new WebTestFactory();
        factory.Votes.Setup(v => v.GetDetailsAsync(999999))
            .ThrowsAsync(new ApiException("not found", 404, string.Empty, new Dictionary<string, IEnumerable<string>>(), null));

        var html = await GetHtml(factory, "/votes/999999");

        html.Should().Contain("не найдено");
    }

    [Fact]
    public async Task BillCard_RendersChronology()
    {
        using var factory = new WebTestFactory();
        factory.Bills.Setup(b => b.GetCardAsync("500091-8")).ReturnsAsync(TestData.Bill500091());

        var html = await GetHtml(factory, "/bills/500091-8");

        html.Should().Contain("Хронология голосований");
        html.Should().Contain("СОЗД");
        html.Should().Contain("третье чтение");
    }

    [Fact]
    public async Task Factions_RendersList()
    {
        using var factory = new WebTestFactory();
        factory.Factions.Setup(f => f.GetAllAsync()).ReturnsAsync(TestData.Factions());

        var html = await GetHtml(factory, "/factions");

        html.Should().Contain("Единая Россия");
        html.Should().Contain("Новые люди");
    }

    [Fact]
    public async Task FactionCard_RendersHistoryAndStats()
    {
        using var factory = new WebTestFactory();
        factory.Factions.Setup(f => f.GetCardAsync("ER")).ReturnsAsync(TestData.Faction("ER", "Единая Россия"));

        var html = await GetHtml(factory, "/factions/ER");

        html.Should().Contain("История названий");
        html.Should().Contain("Статистика по созывам");
        html.Should().Contain("Единая Россия");
    }

    [Fact]
    public async Task Convocations_RendersList()
    {
        using var factory = new WebTestFactory();
        factory.Convocations.Setup(c => c.GetAllAsync()).ReturnsAsync(TestData.Convocations());

        var html = await GetHtml(factory, "/convocations");

        html.Should().Contain("VIII созыв");
        html.Should().Contain("17");
    }

    [Fact]
    public async Task Deputies_RendersListByConvocation()
    {
        using var factory = new WebTestFactory();
        factory.Convocations.Setup(c => c.GetAllAsync()).ReturnsAsync(TestData.Convocations());
        factory.Deputies.Setup(d => d.GetByConvocationAsync(It.IsAny<int?>())).ReturnsAsync(TestData.DeputyList());

        var html = await GetHtml(factory, "/deputies");

        html.Should().Contain("Абакаров Хизри Магомедович");
    }

    [Fact]
    public async Task DeputyCard_RendersCountersAndMembership()
    {
        using var factory = new WebTestFactory();
        factory.Deputies.Setup(d => d.GetCardAsync(99113478)).ReturnsAsync(TestData.Deputy());

        var html = await GetHtml(factory, "/deputies/99113478");

        html.Should().Contain("Абакаров Хизри Магомедович");
        html.Should().Contain("Членство во фракциях");
        html.Should().Contain("Участие");
    }

    [Fact]
    public async Task Search_MalformedConditionIndex_DoesNotCrash()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);
        var html = await GetHtml(factory, "/search?factionConditions%5B99999999999999999999%5D.faction=ER");
        html.Should().Contain("Найдено");
        factory.Votes.Verify(v => v.SearchWithConditionsAsync(
            It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset?>(), It.IsAny<DateTimeOffset?>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<IEnumerable<string>?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<double?>(), It.IsAny<string?>(),
            It.IsAny<int?>(), It.IsAny<int?>(), null, It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Search_ConditionsFromUrl_CappedAtApiLimit()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);
        var url = "/search?" + string.Join("&", Enumerable.Range(0, 15).Select(i => $"factionConditions%5B{i}%5D.faction=ER"));
        var html = await GetHtml(factory, url);
        html.Should().Contain("Найдено");
        factory.Votes.Verify(v => v.SearchWithConditionsAsync(
            It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset?>(), It.IsAny<DateTimeOffset?>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<IEnumerable<string>?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<double?>(), It.IsAny<string?>(),
            It.IsAny<int?>(), It.IsAny<int?>(),
            It.Is<IEnumerable<FactionConditionRequestApiModel>?>(c => c != null && c.Count() == 10),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Search_RendersAllStageAndOutcomeOptions()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);
        var html = await GetHtml(factory, "/search");
        html.Should().Contain("отклонение законопроекта");
        html.Should().Contain("возврат ко второму чтению");
        html.Should().Contain("Неизвестно");
    }

    [Fact]
    public async Task Home_ApiUnavailable_RendersErrorAndPartialData()
    {
        using var factory = new WebTestFactory();
        factory.Stats.Setup(s => s.GetOverviewAsync()).ThrowsAsync(new HttpRequestException("connection refused"));
        factory.Convocations.Setup(c => c.GetAllAsync()).ReturnsAsync(TestData.Convocations());
        var html = await GetHtml(factory, "/");
        html.Should().Contain("Сервис поиска недоступен.");
        html.Should().Contain("VIII созыв");
    }

    [Fact]
    public async Task Home_ApiTimeout_RendersErrorAndPartialData()
    {
        using var factory = new WebTestFactory();
        factory.Stats.Setup(s => s.GetOverviewAsync()).ThrowsAsync(new TaskCanceledException("таймаут"));
        factory.Convocations.Setup(c => c.GetAllAsync()).ReturnsAsync(TestData.Convocations());
        var html = await GetHtml(factory, "/");
        html.Should().Contain("Сервис поиска недоступен.");
        html.Should().Contain("VIII созыв");
    }

    [Fact]
    public async Task Search_QueryStringKeepsSearchTabActive()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);

        var html = await GetHtml(factory, "/search?q=" + Uri.EscapeDataString("алкоголь"));

        html.Should().Contain("href=\"/search\" class=\"nav-link nav-search active\"", "вкладка «Поиск» активна и при строке запроса");
    }

    [Fact]
    public async Task Search_PagerHasJumpInput()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);

        var html = await GetHtml(factory, "/search?q=" + Uri.EscapeDataString("алкоголь") + "&page=3");

        html.Should().Contain("class=\"page-input\"");
        html.Should().Contain("aria-current=\"page\"");
    }

    [Fact]
    public async Task FactionCard_KeepsFactionsTabActive()
    {
        using var factory = new WebTestFactory();
        factory.Factions.Setup(f => f.GetCardAsync("ER")).ReturnsAsync(TestData.Faction("ER", "Единая Россия"));

        var html = await GetHtml(factory, "/factions/ER");

        html.Should().Contain("href=\"/factions\" class=\"nav-dropdown-item active\"", "вкладка «Фракции» активна на карточке и подсвечивает группу «Справочники»");
    }

    [Fact]
    public async Task Search_ApiTimeout_RendersError()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        factory.Votes
            .Setup(v => v.SearchWithConditionsAsync(
                It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset?>(), It.IsAny<DateTimeOffset?>(),
                It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<IEnumerable<string>?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<double?>(), It.IsAny<string?>(),
                It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<IEnumerable<FactionConditionRequestApiModel>?>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new TaskCanceledException("таймаут"));
        var html = await GetHtml(factory, "/search?q=" + Uri.EscapeDataString("алкоголь"));
        html.Should().Contain("Сервис поиска недоступен.");
    }

    [Fact]
    public async Task VoteCard_ApiTimeout_RendersError()
    {
        using var factory = new WebTestFactory();
        factory.Votes.Setup(v => v.GetDetailsAsync(126282)).ThrowsAsync(new TaskCanceledException("таймаут"));
        var html = await GetHtml(factory, "/votes/126282");
        html.Should().Contain("Сервис поиска недоступен.");
    }

    private static bool MatchesS2(IEnumerable<FactionConditionRequestApiModel> conditions)
    {
        var list = conditions.ToList();
        if (list.Count != 2)
        {
            return false;
        }

        return list[0].Faction == "NL" && list[0].Result == "accept" && list[0].Operator == "gte"
            && list[0].Threshold == 70 && list[0].Basis == "members"
            && list[1].Faction == "KPRF" && list[1].Result == "decline" && list[1].Operator == "gte"
            && list[1].Threshold == 50 && list[1].Basis == "members";
    }

    [Fact]
    public async Task Search_ByOfficialFiltersAndSummary_PassesThemToClient()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);

        var html = await GetHtml(factory, "/search?legalBranch=090.000.000&thematicBlock=62699&summary=legalBranch");

        html.Should().Contain("Сводка по разделам отрасли");
        html.Should().Contain("Хозяйственная деятельность");
        // Число в чипе сводки отделено от тире неразрывным пробелом: обычный пробел
        // на границе элементов разметки схлопывается, и выходило «—223»
        html.Should().Contain("Хозяйственная деятельность\u00a0—\u00a0<b>223");
        factory.Votes.Verify(v => v.SearchWithConditionsAsync(
            It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset?>(), It.IsAny<DateTimeOffset?>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), "090.000.000", 62699,
            It.IsAny<IEnumerable<string>?>(), It.IsAny<string?>(), It.IsAny<string?>(),
            "legalBranch", It.IsAny<double?>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<IEnumerable<FactionConditionRequestApiModel>?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task BillCard_RendersOfficialClassification()
    {
        using var factory = new WebTestFactory();
        factory.Bills.Setup(b => b.GetCardAsync("500091-8")).ReturnsAsync(TestData.Bill500091());

        var html = await GetHtml(factory, "/bills/500091-8");

        html.Should().Contain("Официальная классификация");
        html.Should().Contain("Хозяйственная деятельность");
        html.Should().Contain("Экономическая политика");
        html.Should().Contain("Федеральный закон");
        html.Should().Contain("Комитет Государственной Думы по экономической политике");
    }

    [Fact]
    public async Task TagsPage_RendersAspectCardsAndCounters()
    {
        using var factory = new WebTestFactory();
        factory.Tags.Setup(c => c.GetAllAsync()).ReturnsAsync(TestData.TagList().ToList());

        var html = await GetHtml(factory, "/tags");

        html.Should().Contain("Инструмент политики");
        html.Should().Contain("Предметная область");
        html.Should().Contain("Штрафы");
        html.Should().Contain(">12<", "счётчик законопроектов тега");
        html.Should().Contain("экспериментальный");
    }

    [Fact]
    public async Task ModerationTagsPage_RendersCatalogAndQueue()
    {
        using var factory = new WebTestFactory { TestRole = "Moderator" };
        factory.Moderation
            .Setup(m => m.GetTagsAsync(It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<Guid?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<double?>()))
            .ReturnsAsync(TestData.ModerationPage());

        var html = await GetHtml(factory, "/moderation/tags");

        html.Should().Contain("Штрафы");
        html.Should().Contain("совпадение: «штраф»");
        html.Should().Contain("Уверенность", "в очереди видна уверенность привязки");
        html.Should().Contain("Правил в доказательстве: 2");
        html.Should().Contain("Подтвердить");
    }

    [Fact]
    public async Task ModerationQualityPage_RendersCorrectionsAndQuarantine()
    {
        using var factory = new WebTestFactory { TestRole = "Moderator" };
        factory.Moderation
            .Setup(m => m.GetQualityAsync())
            .ReturnsAsync(TestData.QualityPage());

        var html = await GetHtml(factory, "/moderation/quality");

        html.Should().Contain("Заголовок пуст");
        html.Should().Contain("Нормализация стадии");
        html.Should().Contain("О проекте постановления");
    }

    [Fact]
    public async Task AuditPage_RendersRecordsWithSnapshots()
    {
        using var factory = new WebTestFactory { TestRole = "Administrator" };
        factory.Audit
            .Setup(a => a.GetPageAsync(It.IsAny<int?>(), It.IsAny<int?>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .ReturnsAsync(TestData.AuditPage());

        var html = await GetHtml(factory, "/admin/audit");

        html.Should().Contain("tag.merge");
        html.Should().Contain("Дубликат");
        html.Should().Contain("merged");
    }

    [Fact]
    public async Task BillCard_RendersEditorialTags()
    {
        using var factory = new WebTestFactory();
        factory.Bills.Setup(b => b.GetCardAsync("500091-8")).ReturnsAsync(TestData.BillWithTags());

        var html = await GetHtml(factory, "/bills/500091-8");

        html.Should().Contain("Редакционные теги");
        html.Should().Contain("href=\"/search?tags=fines\"");
        html.Should().Contain("Штрафы");
    }

    [Fact]
    public async Task VoteCard_RendersOwnAndInheritedTags()
    {
        using var factory = new WebTestFactory();
        var details = TestData.VoteDetails126282();
        details.Tags = TestData.TagList().ToList();
        factory.Votes.Setup(v => v.GetDetailsAsync(126282)).ReturnsAsync(details);

        var html = await GetHtml(factory, "/votes/126282");

        html.Should().Contain("Редакционные теги");
        html.Should().Contain("href=\"/search?tags=migration\"");
        html.Should().Contain("Миграция");
    }

    [Fact]
    public async Task Search_TagAspectWithoutTags_IsIgnoredAndNotSent()
    {
        using var factory = new WebTestFactory();
        SetupReferences(factory);
        SetupSearch(factory);

        var html = await GetHtml(factory, "/search?tagAspect=subject");

        html.Should().Contain("Аспект тегов учитывается только с выбранными тегами");
        factory.Votes.Verify(v => v.SearchWithConditionsAsync(
            It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<DateTimeOffset?>(), It.IsAny<DateTimeOffset?>(),
            It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<int?>(),
            It.IsAny<IEnumerable<string>?>(), It.IsAny<string?>(), null,
            It.IsAny<string?>(), It.IsAny<double?>(), It.IsAny<string?>(), It.IsAny<int?>(), It.IsAny<int?>(),
            It.IsAny<IEnumerable<FactionConditionRequestApiModel>?>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Карточка законопроекта показывает экспертную важность; форма оценки скрыта от гостя
    /// </summary>
    [Fact]
    public async Task BillCard_RendersExpertImportance()
    {
        using var factory = new WebTestFactory();
        var bill = TestData.Bill500091();
        bill.Importance = new ImportanceApiModel
        {
            BillNumber = bill.Number,
            ExpertScore = 7.5,
            ExpertJustification = "Высокая социальная значимость",
            ExpertAssessedByName = "Тестовый модератор",
            ExpertAssessedAt = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero),
            MethodologyVersion = "expert-v1",
        };
        factory.Bills.Setup(b => b.GetCardAsync("500091-8")).ReturnsAsync(bill);

        var html = await GetHtml(factory, "/bills/500091-8");

        html.Should().Contain("Экспертная важность");
        html.Should().Contain("7,5");
        html.Should().Contain("Высокая социальная значимость");
        html.Should().Contain("expert-v1");
        html.Should().NotContain("Сохранить оценку");
    }

    /// <summary>
    /// Модератор видит точку входа в правку экспертной оценки; форма скрыта до нажатия «Изменить»
    /// </summary>
    [Fact]
    public async Task BillCard_ModeratorSeesImportanceEditEntry()
    {
        using var factory = new WebTestFactory { TestRole = "Moderator" };
        factory.Bills.Setup(b => b.GetCardAsync("500091-8")).ReturnsAsync(TestData.Bill500091());

        var html = await GetHtml(factory, "/bills/500091-8");

        html.Should().Contain("Выставить оценку");
        html.Should().NotContain("Сохранить оценку");
    }

    /// <summary>
    /// Страница сохранённых запросов: список владельца и предзаполнение строки запроса из URL
    /// </summary>
    [Fact]
    public async Task Queries_RendersSavedQueriesAndPrefillsFromUrl()
    {
        using var factory = new WebTestFactory { TestRole = "User" };
        SetupReferences(factory);
        factory.Tags.Setup(client => client.GetAllAsync()).ReturnsAsync(TestData.TagList().ToList());
        factory.Me.Setup(client => client.GetSavedQueriesAsync())
            .ReturnsAsync(new List<SavedQueryApiModel>
            {
                    new()
                    {
                        Id = Guid.NewGuid(),
                        Name = "Алкоголь VIII",
                        QueryString = "/search?q=алкоголь&convocation=8",
                        CreatedAt = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero),
                        UpdatedAt = new DateTimeOffset(2026, 12, 6, 12, 0, 0, TimeSpan.Zero),
                    },
            });
        var url = "/me/queries?query=" + Uri.EscapeDataString("/search?q=" + Uri.EscapeDataString("штраф") + "&convocation=8");

        var html = await GetHtml(factory, url);

        html.Should().Contain("Сохранённые запросы");
        html.Should().Contain("Алкоголь VIII");
        html.Should().Contain("запрос «алкоголь»", "условия показаны словами, а не percent-encoded строкой");
        html.Should().Contain("/search?q=%D1%88%D1%82%D1%80%D0%B0%D1%84&convocation=8");
        html.Should().Contain("Сохранить запрос");
    }

    /// <summary>
    /// Страница коллекций: создание доступно пользователю, список пуст без ошибок
    /// </summary>
    [Fact]
    public async Task Collections_RenderForUser()
    {
        using var factory = new WebTestFactory { TestRole = "User" };

        var html = await GetHtml(factory, "/me/collections");

        html.Should().Contain("Коллекции");
        html.Should().Contain("Создать коллекцию");
        html.Should().Contain("Коллекций пока нет");
    }
}