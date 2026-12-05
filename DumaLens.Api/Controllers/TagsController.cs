using AutoMapper;
using DumaLens.Api.Infrastructure.Authorization;
using DumaLens.Api.Models.Exceptions;
using DumaLens.Api.Models.Tags;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DumaLens.Api.Controllers;

/// <summary>
/// Редакционные теги: публичный справочник, справочник и привязки Модератора (v1.1)
/// </summary>
/// <remarks>
/// Официальные признаки СОЗД — отдельный слой (<c>/api/classifiers</c>) и с редакционными
/// тегами не смешиваются. Физического удаления тегов и привязок нет: объединение и архивация
/// сохраняют историю, отклонение меняет статус.
/// </remarks>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class TagsController : ControllerBase
{
    private readonly ITagService tagService;
    private readonly ITagModerationService tagModerationService;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public TagsController(ITagService tagService, ITagModerationService tagModerationService, IMapper mapper)
    {
        this.tagService = tagService;
        this.tagModerationService = tagModerationService;
        this.mapper = mapper;
    }

    /// <summary>
    /// Публичный справочник: active-теги с approved-привязками и счётчиками
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<TagApiModel>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        var tags = await tagService.GetPublicTags(cancellationToken);
        return Ok(mapper.Map<IReadOnlyCollection<TagApiModel>>(tags));
    }

    /// <summary>
    /// Создание тега (Модератор): статус active, аспект проверяется
    /// </summary>
    /// <param name="request">Данные нового тега</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [Authorize(Policy = AuthorizationPolicies.Moderator)]
    [HttpPost]
    [ProducesResponseType(typeof(TagApiModel), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Create([FromBody] CreateTagRequestApiModel request, CancellationToken cancellationToken)
    {
        var tag = await tagModerationService.Create(mapper.Map<CreateTagModel>(request), GetUser(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, mapper.Map<TagApiModel>(tag));
    }

    /// <summary>
    /// Переименование тега и изменение определения (Модератор)
    /// </summary>
    /// <param name="id">Идентификатор тега</param>
    /// <param name="request">Новые название и определение</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [Authorize(Policy = AuthorizationPolicies.Moderator)]
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(TagApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTagRequestApiModel request, CancellationToken cancellationToken)
    {
        var tag = await tagModerationService.Update(id, mapper.Map<UpdateTagModel>(request), GetUser(), cancellationToken);
        return Ok(mapper.Map<TagApiModel>(tag));
    }

    /// <summary>
    /// Объединение тега с целевым: привязки копируются без дублей, старый тег получает merged (Модератор)
    /// </summary>
    /// <param name="id">Идентификатор объединяемого тега</param>
    /// <param name="request">Целевой тег и причина</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [Authorize(Policy = AuthorizationPolicies.Moderator)]
    [HttpPost("{id:guid}/merge")]
    [ProducesResponseType(typeof(TagApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Merge(Guid id, [FromBody] MergeTagRequestApiModel request, CancellationToken cancellationToken)
    {
        var tag = await tagModerationService.Merge(id, mapper.Map<TagMergeModel>(request), GetUser(), cancellationToken);
        return Ok(mapper.Map<TagApiModel>(tag));
    }

    /// <summary>
    /// Архивация тега: привязки остаются в истории и вне публичной части (Модератор)
    /// </summary>
    /// <param name="id">Идентификатор тега</param>
    /// <param name="request">Причина архивации</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [Authorize(Policy = AuthorizationPolicies.Moderator)]
    [HttpPost("{id:guid}/archive")]
    [ProducesResponseType(typeof(TagApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Archive(Guid id, [FromBody] ArchiveTagRequestApiModel request, CancellationToken cancellationToken)
    {
        var tag = await tagModerationService.Archive(id, mapper.Map<TagArchiveModel>(request), GetUser(), cancellationToken);
        return Ok(mapper.Map<TagApiModel>(tag));
    }

    /// <summary>
    /// Восстановление архивного тега: статус active, привязки и правила остаются (Модератор)
    /// </summary>
    /// <param name="id">Идентификатор тега</param>
    /// <param name="request">Причина восстановления</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [Authorize(Policy = AuthorizationPolicies.Moderator)]
    [HttpPost("{id:guid}/restore")]
    [ProducesResponseType(typeof(TagApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Restore(Guid id, [FromBody] RestoreTagRequestApiModel request, CancellationToken cancellationToken)
    {
        var tag = await tagModerationService.Restore(id, mapper.Map<TagRestoreModel>(request), GetUser(), cancellationToken);
        return Ok(mapper.Map<TagApiModel>(tag));
    }

    /// <summary>
    /// Ручная привязка тега к законопроекту: сразу approved, с аудитом (Модератор)
    /// </summary>
    /// <param name="number">Номер законопроекта</param>
    /// <param name="request">Тег и обоснование</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [Authorize(Policy = AuthorizationPolicies.Moderator)]
    [HttpPost("bills/{number}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AttachToBill(string number, [FromBody] ManualTagRequestApiModel request, CancellationToken cancellationToken)
    {
        await tagModerationService.AttachToBill(number, mapper.Map<ManualTagModel>(request), GetUser(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Ручная привязка тега к голосованию без законопроекта: сразу approved, с аудитом (Модератор)
    /// </summary>
    /// <param name="id">Идентификатор голосования на сайте</param>
    /// <param name="request">Тег и обоснование</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [Authorize(Policy = AuthorizationPolicies.Moderator)]
    [HttpPost("votes/{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> AttachToVote(long id, [FromBody] ManualTagRequestApiModel request, CancellationToken cancellationToken)
    {
        await tagModerationService.AttachToVote(id, mapper.Map<ManualTagModel>(request), GetUser(), cancellationToken);
        return NoContent();
    }

    private CurrentUserModel GetUser()
        => new()
        {
            UserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("В токене отсутствует клейм идентификатора пользователя")),
            Role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
        };
}