using DumaLens.Entities;
using DumaLens.Importer.Sozd;
using DumaLens.Parsing.Contracts.Models;
using FluentAssertions;

namespace DumaLens.Importer.Tests;

/// <summary>
/// Определение кода отрасли по официальному названию раздела классификатора
/// </summary>
public class LegalBranchCodeResolverTests
{
    private static readonly ClassifierCode[] Codes =
    [
        new() { Code = "010.000.000", Level = 1, Name = "Конституционный строй" },
        new() { Code = "080.000.000", Level = 1, Name = "Финансы" },
        new() { Code = "010.010.000", Level = 2, Name = "Конституция Российской Федерации" },
        new() { Code = "080.010.000", Level = 2, Name = "Финансы субъектов" },
    ];

    /// <summary>
    /// В индекс попадают только разделы верхнего уровня: подраздел не должен подменять отрасль
    /// </summary>
    [Fact]
    public void BuildIndex_KeepsOnlyTopLevelSections()
    {
        var index = LegalBranchCodeResolver.BuildIndex(Codes);

        index.Should().HaveCount(2);
        index.Should().ContainKey("Финансы").WhoseValue.Should().Be("080.000.000");
        index.Should().NotContainKey("Конституция Российской Федерации");
        index.Should().NotContainKey("Финансы субъектов");
    }

    /// <summary>
    /// Регистр и внешние пробелы не влияют; неизвестная метка код не получает
    /// </summary>
    [Fact]
    public void TryResolve_IgnoresCaseAndSpaces()
    {
        var index = LegalBranchCodeResolver.BuildIndex(Codes);

        LegalBranchCodeResolver.TryResolve("  финансы ", index, out var code).Should().BeTrue();
        code.Should().Be("080.000.000");
        LegalBranchCodeResolver.TryResolve("Законодательство о финансах и кредите", index, out _).Should().BeFalse();
        LegalBranchCodeResolver.TryResolve("Финансы   субъектов", index, out _).Should().BeFalse();
    }

    /// <summary>
    /// Метка старой карточки, которой нет среди названий разделов, определяется по справочнику соответствий
    /// </summary>
    [Fact]
    public void BuildIndex_ResolvesLabelFromAliases()
    {
        LegalBranchLabelAlias[] aliases =
        [
            new() { Label = "Гражданское законодательство", Code = "030.000.000", Source = "тест" },
        ];

        var index = LegalBranchCodeResolver.BuildIndex(Codes, aliases);

        LegalBranchCodeResolver.TryResolve("  гражданское   законодательство ", index, out var code).Should().BeTrue();
        code.Should().Be("030.000.000");
    }

    /// <summary>
    /// Соответствие из таблицы классификатора важнее совпадения по названию раздела
    /// </summary>
    [Fact]
    public void BuildIndex_AliasOverridesSectionName()
    {
        LegalBranchLabelAlias[] aliases =
        [
            new() { Label = "Финансы", Code = "010.000.000", Source = "тест" },
        ];

        var index = LegalBranchCodeResolver.BuildIndex(Codes, aliases);

        LegalBranchCodeResolver.TryResolve("Финансы", index, out var code).Should().BeTrue();
        code.Should().Be("010.000.000");
    }

    /// <summary>
    /// Код подставляется, сырая метка сохраняется, верхний раздел вычисляется из кода
    /// </summary>
    [Fact]
    public void Apply_ResolvesTextLabelAndKeepsRawLabel()
    {
        var branch = new ParsedLegalBranch { Code = null, RawLabel = "Финансы", TopCode = null };

        var result = LegalBranchCodeResolver.Apply([branch], LegalBranchCodeResolver.BuildIndex(Codes), out var resolved);

        resolved.Should().Be(1);
        result.Should().ContainSingle();
        result[0].Code.Should().Be("080.000.000");
        result[0].TopCode.Should().Be("080");
        result[0].RawLabel.Should().Be("Финансы");
    }

    /// <summary>
    /// Две метки одного законопроекта не должны дать один код: вторая строка отбрасывается
    /// </summary>
    [Fact]
    public void Apply_DropsDuplicateCodeAfterResolution()
    {
        ParsedLegalBranch[] branches =
        [
            new() { Code = "080.000.000", TopCode = "080", RawLabel = "Финансы" },
            new() { Code = null, RawLabel = "финансы" },
        ];

        var result = LegalBranchCodeResolver.Apply(branches, LegalBranchCodeResolver.BuildIndex(Codes), out var resolved);

        resolved.Should().Be(1);
        result.Should().ContainSingle("повтор кода упал бы на уникальном индексе (BillId, Code)");
        result[0].RawLabel.Should().Be("Финансы");
    }
}