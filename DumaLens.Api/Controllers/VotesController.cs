using AutoMapper;
using DumaLens.Api.Models.Exceptions;
using DumaLens.Api.Models.Votes;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;

namespace DumaLens.Api.Controllers;

/// <summary>
/// Поиск голосований и карточки голосований
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class VotesController : ControllerBase
{
    private readonly IVoteSearchService voteSearchService;
    private readonly IVoteCardService voteCardService;
    private readonly IExportService exportService;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public VotesController(IVoteSearchService voteSearchService, IVoteCardService voteCardService, IExportService exportService, IMapper mapper)
    {
        this.voteSearchService = voteSearchService;
        this.voteCardService = voteCardService;
        this.exportService = exportService;
        this.mapper = mapper;
    }

    /// <summary>
    /// Поиск голосований: полнотекстовый запрос, фильтры, фракционные условия, пагинация
    /// </summary>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(VoteSearchResultApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Search([FromQuery] SearchVotesRequestApiModel request, CancellationToken cancellationToken)
    {
        var query = mapper.Map<VoteSearchQueryModel>(request);
        var result = await voteSearchService.Search(query, cancellationToken);
        return Ok(mapper.Map<VoteSearchResultApiModel>(result));
    }

    /// <summary>
    /// Экспорт выборки поиска в CSV или JSON (Пользователь; лимит строк — конфигурация)
    /// </summary>
    /// <remarks>
    /// Файл пишется в тело ответа порциями: выборка на 10 000 строк (десятки мегабайт) не собирается
    /// в памяти целиком — иначе экспорт падает по лимиту памяти контейнера Api. Число строк и лимит
    /// проверяются до первой записи в тело, чтобы ошибка 422 уходила обычным ответом.
    /// </remarks>
    /// <param name="request">Те же фильтры, что у поиска</param>
    /// <param name="format">Формат: csv (по умолчанию) или json</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [Authorize]
    [HttpGet("export")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Export([FromQuery] SearchVotesRequestApiModel request, [FromQuery] string? format, CancellationToken cancellationToken)
    {
        var query = mapper.Map<VoteSearchQueryModel>(request);
        // План проверяет формат и лимит строк до первой записи в тело: 422 не превращается в обрыв ответа.
        // Он же несёт число строк, поэтому запись файла не считает выборку повторно
        var plan = await exportService.PrepareSearchExport(query, format ?? "csv", cancellationToken);
        Response.ContentType = plan.ContentType;
        // Файл собирается на каждый запрос и содержит данные пользователя: кешировать его нельзя
        Response.Headers.CacheControl = "no-store";
        Response.Headers.ContentDisposition = new ContentDispositionHeaderValue("attachment")
        {
            FileNameStar = plan.FileName,
        }.ToString();
        await exportService.WriteSearchExport(plan, Response.Body, cancellationToken);
        await Response.Body.FlushAsync(cancellationToken);
        return new EmptyResult();
    }

    /// <summary>
    /// Полная карточка голосования: сводные счётчики, статистика фракций, голоса депутатов по фракциям
    /// </summary>
    /// <param name="id">Идентификатор голосования на сайте Госдумы</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [AllowAnonymous]
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(VoteDetailsApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetDetails(long id, CancellationToken cancellationToken)
    {
        var vote = await voteCardService.GetDetails(id, cancellationToken);
        return Ok(mapper.Map<VoteDetailsApiModel>(vote));
    }
}