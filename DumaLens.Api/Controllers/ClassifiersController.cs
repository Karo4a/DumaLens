using AutoMapper;
using DumaLens.Api.Models.Classifiers;
using DumaLens.Services.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DumaLens.Api.Controllers;

/// <summary>
/// Справочники официальных признаков СОЗД: отрасли законодательства и тематические блоки
/// </summary>
[ApiController]
[AllowAnonymous]
[Route("api/[controller]")]
[Produces("application/json")]
public class ClassifiersController : ControllerBase
{
    private readonly IClassifierService classifierService;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public ClassifiersController(IClassifierService classifierService, IMapper mapper)
    {
        this.classifierService = classifierService;
        this.mapper = mapper;
    }

    /// <summary>
    /// Справочники для фильтров: двадцать разделов отрасли законодательства и шесть тематических блоков
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpGet]
    [ProducesResponseType(typeof(ClassifierCatalogApiModel), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetCatalog(CancellationToken cancellationToken)
    {
        var catalog = await classifierService.GetCatalog(cancellationToken);
        return Ok(mapper.Map<ClassifierCatalogApiModel>(catalog));
    }
}