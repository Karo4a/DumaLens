using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Запрос очереди модерации: страница, фильтры по тегу, источнику и типу объекта
/// </summary>
public class TagQueueQueryDbModel
{
    /// <summary>
    /// Номер страницы (с 1)
    /// </summary>
    public int Page { get; set; } = 1;

    /// <summary>
    /// Размер страницы
    /// </summary>
    public int PageSize { get; set; } = DumaLens.Entities.ValidationConstants.TagValidationConstants.PageSizeDefault;

    /// <summary>
    /// Фильтр по идентификатору тега (null — все)
    /// </summary>
    public Guid? TagId { get; set; }

    /// <summary>
    /// Фильтр по источнику привязки (null — все)
    /// </summary>
    public TagBindingSource? Source { get; set; }

    /// <summary>
    /// Фильтр по типу объекта: bill или vote (null — все)
    /// </summary>
    public string? EntityType { get; set; }

    /// <summary>
    /// Минимальная уверенность автоматической привязки (null — без фильтра)
    /// </summary>
    public decimal? MinConfidence { get; set; }
}