using AutoMapper;
using DumaLens.Api.Infrastructure.Authorization;
using DumaLens.Api.Models.Bills;
using DumaLens.Api.Models.Exceptions;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace DumaLens.Api.Controllers;

/// <summary>
/// Карточки законопроектов и поиск по части номера
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class BillsController : ControllerBase
{
    private readonly IBillCardService billCardService;
    private readonly IBillImportanceService billImportanceService;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public BillsController(IBillCardService billCardService, IBillImportanceService billImportanceService, IMapper mapper)
    {
        this.billCardService = billCardService;
        this.billImportanceService = billImportanceService;
        this.mapper = mapper;
    }

    /// <summary>
    /// Поиск законопроектов по части номера (автодополнение)
    /// </summary>
    /// <param name="numberPart">Часть номера законопроекта</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [AllowAnonymous]
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<BillSearchItemApiModel>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Search([FromQuery] string? numberPart, CancellationToken cancellationToken)
    {
        var query = new BillSearchQueryModel
        {
            NumberPart = numberPart ?? string.Empty,
        };
        var bills = await billCardService.Search(query, cancellationToken);
        return Ok(mapper.Map<IReadOnlyCollection<BillSearchItemApiModel>>(bills));
    }

    /// <summary>
    /// Карточка законопроекта: номер, ссылка на СОЗД, хронология голосований с позициями фракций
    /// </summary>
    /// <param name="number">Номер законопроекта (например, 500091-8)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [AllowAnonymous]
    [HttpGet("{number}")]
    [ProducesResponseType(typeof(BillApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCard(string number, CancellationToken cancellationToken)
    {
        var bill = await billCardService.GetCard(number, cancellationToken);
        return Ok(mapper.Map<BillApiModel>(bill));
    }

    /// <summary>
    /// Экспертная важность законопроекта (публично); экспертная оценка, автор и дата
    /// </summary>
    /// <param name="number">Номер законопроекта</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [AllowAnonymous]
    [HttpGet("{number}/importance")]
    [ProducesResponseType(typeof(ImportanceApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetImportance(string number, CancellationToken cancellationToken)
    {
        var importance = await billImportanceService.Get(number, cancellationToken);
        return Ok(mapper.Map<ImportanceApiModel>(importance));
    }

    /// <summary>
    /// Установка или пересмотр экспертной оценки (Модератор): 0–10 с шагом 0,5, обоснование обязательно
    /// </summary>
    /// <param name="number">Номер законопроекта</param>
    /// <param name="request">Оценка, обоснование, версия методики</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [Authorize(Policy = AuthorizationPolicies.Moderator)]
    [HttpPut("{number}/importance")]
    [ProducesResponseType(typeof(ImportanceApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiExceptionDetail), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiValidationExceptionDetail), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> SetImportance(string number, [FromBody] SetImportanceRequestApiModel request, CancellationToken cancellationToken)
    {
        var importance = await billImportanceService.Set(
            number,
            mapper.Map<SetImportanceModel>(request),
            GetUser(),
            cancellationToken);
        return Ok(mapper.Map<ImportanceApiModel>(importance));
    }

    private CurrentUserModel GetUser()
        => new()
        {
            UserId = Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
                ?? throw new InvalidOperationException("В токене отсутствует клейм идентификатора пользователя")),
            Role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty,
        };
}