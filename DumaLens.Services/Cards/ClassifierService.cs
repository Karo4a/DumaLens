using DumaLens.Entities.Contracts;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Models;
using Microsoft.Extensions.Caching.Memory;

namespace DumaLens.Services.Cards;

/// <summary>
/// Справочники официальных признаков для фильтров интерфейса
/// </summary>
public class ClassifierService : IClassifierService, IServiceAnchor
{
    private const string CatalogCacheKey = "classifiers:catalog";

    /// <summary>
    /// Время жизни кеша справочника: данные меняются только импортом
    /// </summary>
    private static readonly TimeSpan CatalogCacheLifetime = TimeSpan.FromMinutes(10);

    private readonly IClassifierReadRepository classifierReadRepository;
    private readonly IMemoryCache memoryCache;

    /// <summary>
    /// Конструктор
    /// </summary>
    public ClassifierService(IClassifierReadRepository classifierReadRepository, IMemoryCache memoryCache)
    {
        this.classifierReadRepository = classifierReadRepository;
        this.memoryCache = memoryCache;
    }

    async Task<ClassifierCatalogModel> IClassifierService.GetCatalog(CancellationToken cancellationToken)
    {
        // Справочник — 1169 строк, ~176 КБ JSON: страница поиска запрашивает его и на пререндере,
        // и при инициализации цепи, поэтому без кеша чтение повторялось на каждый визит
        if (memoryCache.TryGetValue(CatalogCacheKey, out ClassifierCatalogModel? cached) && cached is not null)
        {
            return cached;
        }
        var sections = await classifierReadRepository.GetAllSections(cancellationToken);
        var catalog = new ClassifierCatalogModel
        {
            LegalBranches = sections
                .Select(section => new ClassifierSectionModel
                {
                    Code = section.Code,
                    Title = section.Title,
                    Level = section.Level,
                    ParentCode = section.ParentCode,
                })
                .ToList(),
            ThematicBlocks = ThematicBlocksDefault.All
                .Select(block => new ThematicBlockModel
                {
                    Id = block.Id,
                    Name = block.Name,
                })
                .ToList(),
        };
        memoryCache.Set(CatalogCacheKey, catalog, CatalogCacheLifetime);
        return catalog;
    }
}