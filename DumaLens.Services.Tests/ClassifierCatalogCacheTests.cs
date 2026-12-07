using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Services.Cards;
using DumaLens.Services.Contracts;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Moq;
using Xunit;

namespace DumaLens.Services.Tests;

/// <summary>
/// Кеш справочника классификаторов: страница поиска запрашивает его и на пререндере, и в цепи
/// </summary>
public class ClassifierCatalogCacheTests
{
    /// <summary>
    /// Повторный вызов отдаёт тот же каталог без обращения к репозиторию
    /// </summary>
    [Fact]
    public async Task GetCatalogShouldReadRepositoryOnce()
    {
        var repository = new Mock<IClassifierReadRepository>();
        repository
            .Setup(item => item.GetAllSections(It.IsAny<CancellationToken>()))
            .ReturnsAsync([new ClassifierSectionDbModel { Code = "010.000.000", Title = "Раздел", Level = 1 }]);
        var memoryCache = new MemoryCache(new MemoryCacheOptions());
        IClassifierService service = new ClassifierService(repository.Object, memoryCache);

        var first = await service.GetCatalog(CancellationToken.None);
        var second = await service.GetCatalog(CancellationToken.None);

        repository.Verify(item => item.GetAllSections(It.IsAny<CancellationToken>()), Times.Once);
        second.Should().BeSameAs(first, "каталог отдаётся из кеша");
        first.LegalBranches.Should().ContainSingle();
        first.ThematicBlocks.Should().NotBeEmpty();
    }
}