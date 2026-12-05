using AutoMapper;
using DumaLens.Api.Infrastructure.Authorization;
using DumaLens.Api.Models.Tags;
using DumaLens.Entities.ValidationConstants;
using DumaLens.Services.Contracts;
using DumaLens.Services.Contracts.Exceptions;
using DumaLens.Services.Contracts.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Globalization;

namespace DumaLens.Api.Controllers;

/// <summary>
/// Журнал аудита действий ролей (только Администратор, 17-roles-design.md §8)
/// </summary>
[ApiController]
[Authorize(Policy = AuthorizationPolicies.Administrator)]
[Route("api/admin/audit")]
[Produces("application/json")]
public class AuditController : ControllerBase
{
    private readonly IAuditService auditService;
    private readonly IMapper mapper;

    /// <summary>
    /// Конструктор
    /// </summary>
    public AuditController(IAuditService auditService, IMapper mapper)
    {
        this.auditService = auditService;
        this.mapper = mapper;
    }

    /// <summary>
    /// Страница журнала аудита с фильтрами по типу объекта и коду действия
    /// </summary>
    /// <param name="page">Номер страницы (с 1)</param>
    /// <param name="pageSize">Размер страницы (1–200)</param>
    /// <param name="entityType">Фильтр по типу объекта</param>
    /// <param name="action">Фильтр по коду действия</param>
    /// <param name="from">Начало периода по дате записи (включительно)</param>
    /// <param name="to">Конец периода по дате записи (включительно)</param>
    /// <param name="cancellationToken">Токен отмены</param>
    [HttpGet]
    [ProducesResponseType(typeof(AuditPageApiModel), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPage(
        [FromQuery] int page = TagValidationConstants.PageMin,
        [FromQuery] int pageSize = TagValidationConstants.PageSizeDefault,
        [FromQuery] string? entityType = null,
        [FromQuery] string? action = null,
        [FromQuery] string? from = null,
        [FromQuery] string? to = null,
        CancellationToken cancellationToken = default)
    {
        var query = new AuditQueryModel
        {
            Page = page,
            PageSize = pageSize,
            EntityType = entityType,
            Action = action,
            From = ParseDate(from, nameof(from)),
            To = ParseDate(to, nameof(to)),
        };
        var result = await auditService.GetPage(query, cancellationToken);
        return Ok(mapper.Map<AuditPageApiModel>(result));
    }

    /// <summary>
    /// Разбирает дату периода в формате yyyy-MM-dd; некорректное значение — 422
    /// </summary>
    private static DateOnly? ParseDate(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (DateOnly.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return date;
        }

        throw new DumaLensValidationException([InvalidateItemModel.New(field, $"Дата «{value}» не в формате yyyy-MM-dd")]);
    }
}