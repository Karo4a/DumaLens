using AutoMapper;
using DumaLens.Api.Models.Exceptions;
using DumaLens.Api.Models.Me;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DumaLens.Api.Controllers;

/// <summary>
/// Личное рабочее место исследователя: сохранённые запросы, коллекции и экспорт (Э12)
/// </summary>
/// <remarks>
/// Все операции доступны только владельцу: чужие запросы и коллекции неотличимы от отсутствующих (404).
/// Публичного каталога и профилей нет (17-roles-design.md §7).
/// </remarks>
[ApiController]
[Authorize]
[Route("api/me")]
[Produces("application/json")]
public class MeController : ControllerBase
{
    private readonly ISavedQueryService savedQueryService;
    private readonly ICollectionService collectionService;
    private readonly IExportService exportService;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public MeController(
        ISavedQueryService savedQueryService,
        ICollectionService collectionService,
        IExportService exportService,
        IMapper mapper)
    {
        this.savedQueryService = savedQueryService;
        this.collectionService = collectionService;
        this.exportService = exportService;
        this.mapper = mapper;
    }

    /// <summary>
    /// Сохранённые запросы текущего пользователя
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpGet("saved-queries")]
    [ProducesResponseType(typeof(IReadOnlyCollection<SavedQueryApiModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetSavedQueries(CancellationToken cancellationToken)
    {
        var queries = await savedQueryService.GetList(GetUserId(), cancellationToken);
        return Ok(mapper.Map<IReadOnlyCollection<SavedQueryApiModel>>(queries));
    }

    /// <summary>
    /// Сохранение нового поискового запроса
    /// </summary>
    /// <param name="request">Название и каноническая строка запроса</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPost("saved-queries")]
    [ProducesResponseType(typeof(SavedQueryApiModel), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateSavedQuery([FromBody] CreateSavedQueryRequestApiModel request, CancellationToken cancellationToken)
    {
        var query = await savedQueryService.Create(
            mapper.Map<CreateSavedQueryModel>(request),
            GetUserId(),
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, mapper.Map<SavedQueryApiModel>(query));
    }

    /// <summary>
    /// Изменение сохранённого запроса владельца
    /// </summary>
    /// <param name="id">Идентификатор запроса</param>
    /// <param name="request">Название и каноническая строка запроса</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPut("saved-queries/{id:guid}")]
    [ProducesResponseType(typeof(SavedQueryApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateSavedQuery(Guid id, [FromBody] UpdateSavedQueryRequestApiModel request, CancellationToken cancellationToken)
    {
        var query = await savedQueryService.Update(
            id,
            mapper.Map<UpdateSavedQueryModel>(request),
            GetUserId(),
            cancellationToken);
        return Ok(mapper.Map<SavedQueryApiModel>(query));
    }

    /// <summary>
    /// Удаление сохранённого запроса владельца
    /// </summary>
    /// <param name="id">Идентификатор запроса</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpDelete("saved-queries/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteSavedQuery(Guid id, CancellationToken cancellationToken)
    {
        await savedQueryService.Delete(id, GetUserId(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Коллекции текущего пользователя со счётчиками элементов
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpGet("collections")]
    [ProducesResponseType(typeof(IReadOnlyCollection<CollectionApiModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCollections(CancellationToken cancellationToken)
    {
        var collections = await collectionService.GetList(GetUserId(), cancellationToken);
        return Ok(mapper.Map<IReadOnlyCollection<CollectionApiModel>>(collections));
    }

    /// <summary>
    /// Коллекция владельца с элементами
    /// </summary>
    /// <param name="id">Идентификатор коллекции</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpGet("collections/{id:guid}")]
    [ProducesResponseType(typeof(CollectionApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCollection(Guid id, CancellationToken cancellationToken)
    {
        var collection = await collectionService.Get(id, GetUserId(), cancellationToken);
        return Ok(mapper.Map<CollectionApiModel>(collection));
    }

    /// <summary>
    /// Создание личной коллекции
    /// </summary>
    /// <param name="request">Название и описание</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPost("collections")]
    [ProducesResponseType(typeof(CollectionApiModel), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateCollection([FromBody] CreateCollectionRequestApiModel request, CancellationToken cancellationToken)
    {
        var collection = await collectionService.Create(
            mapper.Map<CreateCollectionModel>(request),
            GetUserId(),
            cancellationToken);
        return StatusCode(StatusCodes.Status201Created, mapper.Map<CollectionApiModel>(collection));
    }

    /// <summary>
    /// Изменение названия и описания коллекции владельца
    /// </summary>
    /// <param name="id">Идентификатор коллекции</param>
    /// <param name="request">Название и описание</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPut("collections/{id:guid}")]
    [ProducesResponseType(typeof(CollectionApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateCollection(Guid id, [FromBody] UpdateCollectionRequestApiModel request, CancellationToken cancellationToken)
    {
        var collection = await collectionService.Update(
            id,
            mapper.Map<UpdateCollectionModel>(request),
            GetUserId(),
            cancellationToken);
        return Ok(mapper.Map<CollectionApiModel>(collection));
    }

    /// <summary>
    /// Удаление коллекции владельца
    /// </summary>
    /// <param name="id">Идентификатор коллекции</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpDelete("collections/{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteCollection(Guid id, CancellationToken cancellationToken)
    {
        await collectionService.Delete(id, GetUserId(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Добавление голосования или законопроекта в коллекцию владельца
    /// </summary>
    /// <param name="id">Идентификатор коллекции</param>
    /// <param name="request">Тип и ключ элемента</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPost("collections/{id:guid}/items")]
    [ProducesResponseType(typeof(CollectionItemApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(CollectionItemApiModel), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AddCollectionItem(Guid id, [FromBody] AddCollectionItemRequestApiModel request, CancellationToken cancellationToken)
    {
        var result = await collectionService.AddItem(
            id,
            mapper.Map<AddCollectionItemModel>(request),
            GetUserId(),
            cancellationToken);
        var item = mapper.Map<CollectionItemApiModel>(result.Item);
        return result.Created
            ? StatusCode(StatusCodes.Status201Created, item)
            : Ok(item);
    }

    /// <summary>
    /// Удаление элемента коллекции владельца
    /// </summary>
    /// <param name="id">Идентификатор коллекции</param>
    /// <param name="itemType">Тип элемента (vote/bill)</param>
    /// <param name="itemKey">Ключ элемента (id сайта или номер законопроекта)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpDelete("collections/{id:guid}/items")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RemoveCollectionItem(Guid id, [FromQuery] string itemType, [FromQuery] string itemKey, CancellationToken cancellationToken)
    {
        await collectionService.RemoveItem(id, itemType, itemKey, GetUserId(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Экспорт коллекции владельца в CSV или JSON
    /// </summary>
    /// <param name="id">Идентификатор коллекции</param>
    /// <param name="format">Формат: csv (по умолчанию) или json</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpGet("collections/{id:guid}/export")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ExportCollection(Guid id, [FromQuery] string? format, CancellationToken cancellationToken)
    {
        var file = await exportService.ExportCollection(id, format ?? "csv", GetUserId(), cancellationToken);
        return File(file.Content, file.ContentType, file.FileName);
    }

    private Guid GetUserId()
        => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("В токене отсутствует клейм идентификатора пользователя"));
}