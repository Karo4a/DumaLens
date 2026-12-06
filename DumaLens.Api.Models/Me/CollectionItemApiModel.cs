using DumaLens.Entities.Contracts.Enums;

namespace DumaLens.Api.Models.Me;

/// <summary>
/// Элемент личной коллекции
/// </summary>
public class CollectionItemApiModel
{
    /// <summary>
    /// Тип элемента (vote/bill)
    /// </summary>
    public string ItemType { get; set; } = string.Empty;

    /// <summary>
    /// Ключ элемента (id сайта или номер законопроекта)
    /// </summary>
    public string ItemKey { get; set; } = string.Empty;

    /// <summary>
    /// Название
    /// </summary>
    public string Title { get; set; } = string.Empty;

    /// <summary>
    /// Ссылка на карточку
    /// </summary>
    public string Href { get; set; } = string.Empty;

    /// <summary>
    /// Номер законопроекта
    /// </summary>
    public string? BillNumber { get; set; }

    /// <summary>
    /// Дата голосования
    /// </summary>
    public DateTimeOffset? VotedAt { get; set; }

    /// <summary>
    /// Стадия голосования
    /// </summary>
    public VoteStage? Stage { get; set; }

    /// <summary>
    /// Итог голосования
    /// </summary>
    public VoteOutcome? Outcome { get; set; }

    /// <summary>
    /// Экспертная важность законопроекта
    /// </summary>
    public decimal? ExpertScore { get; set; }
}