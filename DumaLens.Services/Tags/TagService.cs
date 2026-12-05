using AutoMapper;
using DumaLens.Repositories.Contracts.ReadRepositories;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Models;

namespace DumaLens.Services.Tags;

/// <inheritdoc cref="ITagService"/>
public class TagService : ITagService, IServiceAnchor
{
    private readonly ITagReadRepository tagReadRepository;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public TagService(ITagReadRepository tagReadRepository, IMapper mapper)
    {
        this.tagReadRepository = tagReadRepository;
        this.mapper = mapper;
    }

    async Task<IReadOnlyCollection<TagModel>> ITagService.GetPublicTags(CancellationToken cancellationToken)
    {
        var tags = await tagReadRepository.GetPublicTags(cancellationToken);
        return mapper.Map<IReadOnlyCollection<TagModel>>(tags);
    }
}