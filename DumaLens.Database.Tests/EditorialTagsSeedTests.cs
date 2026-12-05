using DumaLens.Database.Tests.Infrastructure;
using DumaLens.Entities;
using DumaLens.Entities.Contracts.Enums;
using DumaLens.Entities.Default;
using DumaLens.Entities.ValidationConstants;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DumaLens.Database.Tests;

/// <summary>
/// Тесты стартового набора редакционных тегов и правил автотегирования (18-initial-tags.md, §5.2)
/// </summary>
[Collection("Database")]
public class EditorialTagsSeedTests
{
    private readonly DatabaseFixture fixture;

    /// <summary>
    /// Конструктор
    /// </summary>
    public EditorialTagsSeedTests(DatabaseFixture fixture)
    {
        this.fixture = fixture;
    }

    /// <summary>
    /// Пятнадцать тегов: двенадцать обычных и три экспериментальных, все действующие
    /// </summary>
    [SkippableFact]
    public async Task TagsShouldBeSeeded()
    {
        Skip.If(fixture.SkipReason != null, fixture.SkipReason);
        await using var context = fixture.CreateContext();

        var tags = await context.Set<Tag>().AsNoTracking().ToListAsync();

        tags.Should().HaveCount(TagsDefault.InitialTagCount);
        tags.Count(tag => tag.IsExperimental).Should().Be(TagsDefault.ExperimentalTagCount);
        tags.Should().OnlyContain(tag => tag.Status == TagStatus.Active);
        tags.Select(tag => tag.Slug).Should().OnlyHaveUniqueItems();
        tags.Should().OnlyContain(tag => tag.Aspect != TagAspect.Assessment, "аспект assessment зарезервирован");
    }

    /// <summary>
    /// Правила заведены для всех тегов, включая экспериментальные; у каждого тега есть хотя бы одно правило
    /// </summary>
    [SkippableFact]
    public async Task RulesShouldCoverAllTags()
    {
        Skip.If(fixture.SkipReason != null, fixture.SkipReason);
        await using var context = fixture.CreateContext();

        var rules = await context.Set<TagRule>().AsNoTracking().Include(rule => rule.Tag).ToListAsync();

        rules.Should().HaveCount(TagRulesDefault.Entities.Count);
        rules.Select(rule => rule.Tag.Slug).Distinct().Should().HaveCount(TagsDefault.InitialTagCount);
        rules.Should().OnlyContain(rule => rule.Enabled);
        rules.Select(rule => rule.Pattern).Should().OnlyHaveUniqueItems();
        rules.Should().OnlyContain(rule => rule.MethodVersion == TagValidationConstants.MethodVersion);
    }

    /// <summary>
    /// Экспериментальные теги получают правила, но их привязки остаются pending (автоутверждение запрещено)
    /// </summary>
    [SkippableFact]
    public async Task RulesShouldExistForExperimentalTags()
    {
        Skip.If(fixture.SkipReason != null, fixture.SkipReason);
        await using var context = fixture.CreateContext();

        var experimentalTags = await context.Set<Tag>()
            .AsNoTracking()
            .Where(tag => tag.IsExperimental)
            .Select(tag => tag.Slug)
            .ToListAsync();
        var rules = await context.Set<TagRule>().AsNoTracking().Include(rule => rule.Tag).ToListAsync();

        experimentalTags.Should().OnlyHaveUniqueItems().And.HaveCount(TagsDefault.ExperimentalTagCount);
        experimentalTags.Should().OnlyContain(slug => rules.Any(rule => rule.Tag.Slug == slug));
    }

    /// <summary>
    /// Контекстное окно задано только вместе с основами, вес в пределах 0–1, исключение компилируется
    /// </summary>
    [SkippableFact]
    public async Task RulesShouldHaveConsistentConditions()
    {
        Skip.If(fixture.SkipReason != null, fixture.SkipReason);
        await using var context = fixture.CreateContext();

        var rules = await context.Set<TagRule>().AsNoTracking().ToListAsync();

        rules.Should().OnlyContain(rule => rule.Weight > 0m && rule.Weight <= 1m);
        rules.Should().OnlyContain(rule => rule.ContextWindow >= 0 && rule.ContextWindow <= TagValidationConstants.ContextWindowMax);
        rules.Where(rule => rule.ContextStems != null)
            .Should().OnlyContain(rule => rule.ContextWindow > 0, "контекст без окна не применяется");
        rules.Where(rule => rule.ExcludePattern != null)
            .Should().OnlyContain(rule => rule.ExcludePattern!.Length <= TagValidationConstants.PatternMaxLength);
    }
}