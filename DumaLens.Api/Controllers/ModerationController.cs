using AutoMapper;
using DumaLens.Api.Infrastructure.Authorization;
using DumaLens.Api.Models.Exceptions;
using DumaLens.Api.Models.Tags;
using DumaLens.Entities.ValidationConstants;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DumaLens.Api.Controllers;

/// <summary>
/// Модерация редакционного слоя: справочник тегов, очередь привязок, правила и качество данных
/// </summary>
/// <remarks>
/// Доступ — роль Модератор и выше (политика <c>Moderator</c>). Каждое действие пишет запись
/// журнала аудита; журнал читает Администратор через <c>/api/admin/audit</c>.
/// </remarks>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Moderator)]
[Route("api/[controller]")]
[Produces("application/json")]
public class ModerationController : ControllerBase
{
    private readonly ITagModerationService tagModerationService;
    private readonly ITagRuleService tagRuleService;
    private readonly IDataQualityService dataQualityService;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public ModerationController(
        ITagModerationService tagModerationService,
        ITagRuleService tagRuleService,
        IDataQualityService dataQualityService,
        IMapper mapper)
    {
        this.tagModerationService = tagModerationService;
        this.tagRuleService = tagRuleService;
        this.dataQualityService = dataQualityService;
        this.mapper = mapper;
    }

    /// <summary>
    /// Справочник всех тегов (включая merged/archived) и очередь pending-привязок
    /// </summary>
    /// <param name="queuePage">Номер страницы очереди (с 1)</param>
    /// <param name="queuePageSize">Размер страницы очереди</param>
    /// <param name="tagId">Фильтр по идентификатору тега</param>
    /// <param name="source">Фильтр по источнику: auto_keyword или manual</param>
    /// <param name="entityType">Фильтр по типу объекта: bill или vote</param>
    /// <param name="minConfidence">Минимальная уверенность автоматической привязки (0–1)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpGet("tags")]
    [ProducesResponseType(typeof(TagModerationPageApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetTags(
        [FromQuery] int queuePage = TagValidationConstants.PageMin,
        [FromQuery] int queuePageSize = TagValidationConstants.PageSizeDefault,
        [FromQuery] Guid? tagId = null,
        [FromQuery] string? source = null,
        [FromQuery] string? entityType = null,
        [FromQuery] decimal? minConfidence = null,
        CancellationToken cancellationToken = default)
    {
        var page = await tagModerationService.GetCatalog(new TagQueueQueryModel
        {
            Page = queuePage,
            PageSize = queuePageSize,
            TagId = tagId,
            Source = source,
            EntityType = entityType,
            MinConfidence = minConfidence,
        }, cancellationToken);
        return Ok(mapper.Map<TagModerationPageApiModel>(page));
    }

    /// <summary>
    /// Подтверждение привязки из очереди (pending → approved)
    /// </summary>
    /// <param name="request">Объект привязки и тег</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPost("bindings/approve")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ApproveBinding([FromBody] TagBindingDecisionRequestApiModel request, CancellationToken cancellationToken)
    {
        await tagModerationService.ApproveBinding(mapper.Map<TagBindingDecisionModel>(request), GetUser(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Отклонение привязки из очереди с обязательной причиной (pending → rejected)
    /// </summary>
    /// <param name="request">Объект привязки, тег и причина</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPost("bindings/reject")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RejectBinding([FromBody] TagBindingDecisionRequestApiModel request, CancellationToken cancellationToken)
    {
        await tagModerationService.RejectBinding(mapper.Map<TagBindingDecisionModel>(request), GetUser(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Экран качества данных: карантин, голосования без стадии, история исправлений
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpGet("quality")]
    [ProducesResponseType(typeof(QualityPageApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetQuality(CancellationToken cancellationToken)
    {
        var page = await dataQualityService.GetPage(cancellationToken);
        return Ok(mapper.Map<QualityPageApiModel>(page));
    }

    /// <summary>
    /// Применение исправления нормализации голосования (stage, bill, title) с аудитом
    /// </summary>
    /// <param name="request">Голосование, поле, значение и причина</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPost("corrections")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ApplyCorrection([FromBody] ApplyCorrectionRequestApiModel request, CancellationToken cancellationToken)
    {
        await dataQualityService.Apply(mapper.Map<ApplyCorrectionModel>(request), GetUser(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Откат исправления: возвращает прежнее значение, новая запись не удаляет историю
    /// </summary>
    /// <param name="id">Идентификатор исправления</param>
    /// <param name="reason">Причина отката</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPost("corrections/{id:guid}/revert")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> RevertCorrection(Guid id, [FromQuery] string reason, CancellationToken cancellationToken)
    {
        await dataQualityService.Revert(id, reason, GetUser(), cancellationToken);
        return NoContent();
    }

    /// <summary>
    /// Справочник правил автотегирования
    /// </summary>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpGet("tag-rules")]
    [ProducesResponseType(typeof(IReadOnlyCollection<TagRuleApiModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetRules(CancellationToken cancellationToken)
    {
        var rules = await tagRuleService.GetRules(cancellationToken);
        return Ok(mapper.Map<IReadOnlyCollection<TagRuleApiModel>>(rules));
    }

    /// <summary>
    /// Создание правила автотегирования; экспериментальный тег правилу недоступен
    /// </summary>
    /// <param name="request">Тег, шаблон и поле</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPost("tag-rules")]
    [ProducesResponseType(typeof(TagRuleApiModel), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> CreateRule([FromBody] CreateTagRuleRequestApiModel request, CancellationToken cancellationToken)
    {
        var rule = await tagRuleService.Create(mapper.Map<CreateTagRuleModel>(request), GetUser(), cancellationToken);
        return StatusCode(StatusCodes.Status201Created, mapper.Map<TagRuleApiModel>(rule));
    }

    /// <summary>
    /// Изменение правила автотегирования
    /// </summary>
    /// <param name="id">Идентификатор правила</param>
    /// <param name="request">Шаблон, поле и признак включения</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPut("tag-rules/{id:guid}")]
    [ProducesResponseType(typeof(TagRuleApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> UpdateRule(Guid id, [FromBody] UpdateTagRuleRequestApiModel request, CancellationToken cancellationToken)
    {
        var rule = await tagRuleService.Update(id, mapper.Map<UpdateTagRuleModel>(request), GetUser(), cancellationToken);
        return Ok(mapper.Map<TagRuleApiModel>(rule));
    }

    /// <summary>
    /// Применение правил: совпадения создают pending-привязки (идемпотентно; DryRun — только замер)
    /// </summary>
    /// <param name="request">Режим, ограничение выборки и набор правил</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpPost("tag-rules/apply")]
    [ProducesResponseType(typeof(TagRuleApplyResultApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> ApplyRules([FromBody] ApplyTagRulesRequestApiModel request, CancellationToken cancellationToken)
    {
        var result = await tagRuleService.Apply(mapper.Map<ApplyTagRulesModel>(request), GetUser(), cancellationToken);
        return Ok(mapper.Map<TagRuleApplyResultApiModel>(result));
    }

    private CurrentUserModel GetUser()
        => new()
        {
            UserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("В токене отсутствует клейм идентификатора пользователя")),
            Role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
        };
}