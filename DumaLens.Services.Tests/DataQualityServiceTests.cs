using AutoMapper;
using DumaLens.Context.Tests;
using DumaLens.Entities;
using DumaLens.Entities.Contracts.Enums;
using DumaLens.Repositories.ReadRepositories;
using DumaLens.Repositories.WriteRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;
using DumaLens.Services.Infrastructure;
using DumaLens.Services.Tags;
using DumaLens.Services.Tests.Infrastructure;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DumaLens.Services.Tests;

/// <summary>
/// Тесты качества данных: исправления нормализации и защита отката от затирания более поздней правки
/// </summary>
public class DataQualityServiceTests : DumaLensContextInMemory
{
    private const long SiteId = 4242;
    private const string StageField = "stage";

    private readonly TestDateTimeProvider dateTimeProvider = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
    private readonly IDataQualityService dataQualityService;
    private readonly CurrentUserModel moderator = new() { UserId = Guid.NewGuid(), Role = "Moderator" };

    /// <summary>
    /// Конструктор: реальные репозитории и сервисы поверх InMemory-контекста
    /// </summary>
    public DataQualityServiceTests()
    {
        var mapper = new MapperConfiguration(configuration => configuration.AddProfile<ServiceProfile>()).CreateMapper();
        var tagReadRepository = new TagReadRepository(Context);
        var auditService = new AuditService(new AuditEntryWriteRepository(Context, dateTimeProvider), tagReadRepository, dateTimeProvider, mapper);
        dataQualityService = new DataQualityService(
            new ValidateService(),
            tagReadRepository,
            new VoteWriteRepository(Context, dateTimeProvider),
            new BillReadRepository(Context),
            new DataCorrectionWriteRepository(Context, dateTimeProvider),
            auditService,
            UnitOfWork,
            dateTimeProvider,
            mapper);
    }

    /// <summary>
    /// Причина отката ограничена длиной колонки: 512+ символов — 422, а не ошибка базы
    /// </summary>
    [Fact]
    public async Task RevertShouldRejectTooLongReason()
    {
        // Arrange
        var vote = await AddVote();
        var correction = AddCorrection("FirstReading", "SecondReading", dateTimeProvider.UtcNow());
        await SaveChanges();

        // Act / Assert
        await FluentActions.Awaiting(() => dataQualityService.Revert(
                correction.Id,
                new string('я', 513),
                moderator,
                CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();
        (await Context.Set<Vote>().AsNoTracking().SingleAsync(x => x.Id == vote.Id)).Stage.Should().Be(VoteStage.ThirdReading);
    }

    /// <summary>
    /// Откат более ранней коррекции запрещён, если то же поле правилось позже; откат последней проходит
    /// </summary>
    [Fact]
    public async Task RevertShouldRejectWhenFieldWasCorrectedLater()
    {
        // Arrange
        var vote = await AddVote();
        var start = dateTimeProvider.UtcNow();
        var older = AddCorrection("FirstReading", "SecondReading", start);
        var newer = AddCorrection("SecondReading", "ThirdReading", start.AddMinutes(5));
        await SaveChanges();

        // Act / Assert
        await FluentActions.Awaiting(() => dataQualityService.Revert(older.Id, "Ошибочная правка", moderator, CancellationToken.None))
            .Should().ThrowAsync<DumaLensValidationException>();

        await dataQualityService.Revert(newer.Id, "Ошибочная правка", moderator, CancellationToken.None);

        var stored = await Context.Set<Vote>().AsNoTracking().SingleAsync(x => x.Id == vote.Id);
        stored.Stage.Should().Be(VoteStage.SecondReading);
        (await Context.Set<DataCorrection>().AsNoTracking().SingleAsync(x => x.Id == newer.Id)).Status.Should().Be(CorrectionStatus.Reverted);
        (await Context.Set<DataCorrection>().AsNoTracking().SingleAsync(x => x.Id == older.Id)).Status.Should().Be(CorrectionStatus.Applied);
    }

    private async Task<Vote> AddVote()
    {
        var convocation = await PrepareConvocation();
        var vote = new Vote
        {
            Id = Guid.NewGuid(),
            SiteId = SiteId,
            Title = "О проекте постановления",
            VotedAt = dateTimeProvider.UtcNow(),
            UtcOffsetMinutes = 180,
            ConvocationId = convocation.Id,
            Stage = VoteStage.ThirdReading,
            Outcome = VoteOutcome.Accepted,
            HasResults = true,
            Source = VoteSource.Archive,
            CreatedAt = dateTimeProvider.UtcNow(),
            UpdatedAt = dateTimeProvider.UtcNow(),
        };
        Context.Add(vote);
        await Task.CompletedTask;
        return vote;
    }

    private DataCorrection AddCorrection(string oldValue, string newValue, DateTimeOffset createdAt)
    {
        var correction = new DataCorrection
        {
            Id = Guid.NewGuid(),
            EntityType = "vote",
            EntityId = SiteId.ToString(System.Globalization.CultureInfo.InvariantCulture),
            Field = StageField,
            OldValue = oldValue,
            NewValue = newValue,
            Reason = "Исправление стадии",
            Status = CorrectionStatus.Applied,
            CreatedBy = moderator.UserId,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
        };
        Context.Add(correction);
        return correction;
    }

    private async Task SaveChanges() => await UnitOfWork.SaveChangesAsync(CancellationToken.None);
}