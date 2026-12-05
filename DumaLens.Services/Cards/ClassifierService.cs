using DumaLens.Entities.Contracts;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Cards;

/// <summary>
/// Справочники официальных признаков для фильтров интерфейса
/// </summary>
public class ClassifierService : IClassifierService, IServiceAnchor
{
    private readonly IClassifierReadRepository classifierReadRepository;

    /// <summary>
    /// Конструктор
    /// </summary>
    public ClassifierService(IClassifierReadRepository classifierReadRepository)
    {
        this.classifierReadRepository = classifierReadRepository;
    }

    async Task<ClassifierCatalogModel> IClassifierService.GetCatalog(CancellationToken cancellationToken)
    {
        var sections = await classifierReadRepository.GetAllSections(cancellationToken);
        return new ClassifierCatalogModel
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
    }
}