using DumaLens.Parsing.Tests.Infrastructure;
using FluentAssertions;
using Xunit;

namespace DumaLens.Parsing.Tests;

/// <summary>
/// Тесты парсера карточки законопроекта СОЗД на реальных фикстурах паспортной таблицы (Э11.0)
/// </summary>
public class SozdBillParserTests
{
    private readonly SozdBillParser parser = new();

    /// <summary>
    /// 368058-8: одна отрасль, три уровня пути — три строки, верхний раздел вычислен у каждой
    /// </summary>
    [Fact]
    public void Parse_PathThreeLevels_KeepsEveryLevelAsRow()
    {
        var card = parser.Parse(FixtureFiles.Html("sozd_368058-8.html"));

        card.LegalBranches.Should().HaveCount(3);
        card.LegalBranches.Select(x => x.Code).Should().ContainInOrder("180.000.000", "180.020.000", "180.020.040");
        card.LegalBranches.Should().OnlyContain(x => x.TopCode == "180");
        card.LegalBranches.Select(x => x.RawLabel).Should().ContainInOrder(
            "Правосудие",
            "Судоустройство. Судебная система",
            "Статус судей в Российской Федерации. Органы судейского сообщества");
        card.ThematicBlockName.Should().Be("Государственное строительство и конституционные права граждан");
        card.Form.Should().Be("Федеральный закон");
        card.ResponsibleCommittee.Should().Be("Комитет Государственной Думы по государственному строительству и законодательству");
        card.ProfileCommittee.Should().Be("Комитет Государственной Думы по государственному строительству и законодательству");
        card.ProgramMembership.Should().BeNull();
    }

    /// <summary>
    /// 953580-7: двенадцать отраслей в одной строке — запятая внутри названия не создаёт лишних записей
    /// </summary>
    [Fact]
    public void Parse_ManyBranches_SplitsByNextCodeOnly()
    {
        var card = parser.Parse(FixtureFiles.Html("sozd_953580-7.html"));

        card.LegalBranches.Should().HaveCount(12);
        card.LegalBranches.Should().OnlyContain(x => x.Code != null);
        card.LegalBranches.Select(x => x.TopCode).Distinct().Should().BeEquivalentTo(
            ["020", "030", "050", "060", "080", "090", "100", "110", "130", "140", "160"]);
        var customs = card.LegalBranches.Single(x => x.Code == "100.120.000");
        customs.RawLabel.Should().Be("Таможенно-тарифное регулирование");
        customs.TopCode.Should().Be("100");
        card.LegalBranches.Select(x => x.RawLabel).Should().Contain("Внешнеэкономическая деятельность. Таможенное дело");
    }

    /// <summary>
    /// 732740-6: две отрасли и отсутствующий тематический блок — это nullable-поле, а не ошибка
    /// </summary>
    [Fact]
    public void Parse_TwoBranchesWithoutThematicBlock_LeavesBlockNull()
    {
        var card = parser.Parse(FixtureFiles.Html("sozd_732740-6.html"));

        card.LegalBranches.Select(x => x.Code).Should().BeEquivalentTo(["030.000.000", "080.000.000"]);
        card.ThematicBlockName.Should().BeNull();
        card.Form.Should().Be("Федеральный закон");
        card.ProfileCommittee.Should().Be("Комитет Государственной Думы по гражданскому, уголовному, арбитражному и процессуальному законодательству");
    }

    /// <summary>
    /// 111764-4: отрасль только текстом — код не подставляется, метка сохраняется как сырая
    /// </summary>
    [Fact]
    public void Parse_TextOnlyBranch_KeepsRawLabelWithoutCode()
    {
        var card = parser.Parse(FixtureFiles.Html("sozd_111764-4.html"));

        card.LegalBranches.Should().ContainSingle();
        var branch = card.LegalBranches.Single();
        branch.Code.Should().BeNull();
        branch.TopCode.Should().BeNull();
        branch.RawLabel.Should().Be("Конституционный строй");
        card.ThematicBlockName.Should().Be("Государственное строительство и конституционные права граждан");
    }

    /// <summary>
    /// 1332591-8: только лист без верхних уровней и комитет с запятой в названии — строка сохраняется целиком
    /// </summary>
    [Fact]
    public void Parse_IncompletePathAndCommitteeWithComma_KeepsRowIntact()
    {
        var card = parser.Parse(FixtureFiles.Html("sozd_1332591-8.html"));

        card.LegalBranches.Should().ContainSingle();
        var branch = card.LegalBranches.Single();
        branch.Code.Should().Be("060.010.070");
        branch.TopCode.Should().Be("060");
        branch.RawLabel.Should().Be("Трудовая миграция");

        const string committee = "Комитет Государственной Думы по делам Содружества Независимых Государств, евразийской интеграции и связям с соотечественниками";
        card.ResponsibleCommittee.Should().Be(committee);
        card.ProfileCommittee.Should().Be(committee);
        card.ProgramMembership.Should().Be("Включен в примерную программу решением Государственной Думы на декабрь 2026 года");
    }

    /// <summary>
    /// 1135461-6: «(см. также …)» — часть названия отрасли, а не отдельные отрасли;
    /// скобки и запятые внутри них не дробят значение
    /// </summary>
    [Fact]
    public void Parse_ParentheticalReferences_AreNotSplit()
    {
        var card = parser.Parse(FixtureFiles.Html("sozd_1135461-6.html"));

        card.LegalBranches.Should().HaveCount(7);
        card.LegalBranches.Select(x => x.Code).Should().ContainInOrder(
            "010.000.000", "010.050.000", "010.050.020", "010.050.050", "020.000.000", "020.040.000", "020.040.060");
        card.LegalBranches.Should().OnlyContain(x => x.RawLabel != ")" && x.RawLabel != x.Code);
        card.LegalBranches.Single(x => x.Code == "010.050.020").RawLabel.Should().Be(
            "Иностранные граждане и лица без гражданства. Политическое убежище (см. также 030.150.020, 030.150.180, 040.090.000, 180.040.060, 180.050.050, 180.080.090, 200.050.020)");
        card.LegalBranches.Single(x => x.Code == "010.050.050").RawLabel.Should().Be(
            "Миграция (см. также 060.010.070, 200.050.040)");
        card.ThematicBlockName.Should().Be("Государственное строительство и конституционные права граждан");
    }

    /// <summary>
    /// 78711-8: одна отрасль верхнего уровня
    /// </summary>
    [Fact]
    public void Parse_SingleTopLevelBranch_ComputesTopCode()
    {
        var card = parser.Parse(FixtureFiles.Html("sozd_78711-8.html"));

        card.LegalBranches.Should().ContainSingle();
        card.LegalBranches.Single().Code.Should().Be("030.000.000");
        card.LegalBranches.Single().TopCode.Should().Be("030");
        card.LegalBranches.Single().RawLabel.Should().Be("Гражданское право");
    }

    /// <summary>
    /// 500091-8: отрасль 090 при тематическом блоке «Экономическая политика» (рассогласование не исправляется)
    /// </summary>
    [Fact]
    public void Parse_AlcoholBill_KeepsOfficialTopicAsIs()
    {
        var card = parser.Parse(FixtureFiles.Html("sozd_500091-8.html"));

        card.LegalBranches.Single().Code.Should().Be("090.000.000");
        card.ThematicBlockName.Should().Be("Экономическая политика");
    }

    /// <summary>
    /// 101234-8: персональные данные отнесены к блоку «Оборона и безопасность» — значение не подменяется
    /// </summary>
    [Fact]
    public void Parse_PersonalDataBill_KeepsMismatchingTopic()
    {
        var card = parser.Parse(FixtureFiles.Html("sozd_101234-8.html"));

        card.LegalBranches.Single().Code.Should().Be("120.030.060");
        card.LegalBranches.Single().TopCode.Should().Be("120");
        card.ThematicBlockName.Should().Be("Оборона и безопасность");
    }

    /// <summary>
    /// HTML без паспортной таблицы: пустая карточка без исключения
    /// </summary>
    [Fact]
    public void Parse_HtmlWithoutPassportTable_ReturnsEmptyCard()
    {
        var card = parser.Parse("<html><body><div>Нет таблицы</div></body></html>");

        card.LegalBranches.Should().BeEmpty();
        card.ThematicBlockName.Should().BeNull();
        card.Form.Should().BeNull();
        card.ResponsibleCommittee.Should().BeNull();
        card.ProfileCommittee.Should().BeNull();
        card.ProgramMembership.Should().BeNull();
    }
}