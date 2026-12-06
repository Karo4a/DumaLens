namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Выборка поиска для экспорта (без пагинации)
/// </summary>
public class VoteSearchExportModel
{
    /// <summary>
    /// Общее число совпадений
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Строки выборки в порядке сортировки запроса
    /// </summary>
    public IReadOnlyCollection<VoteSearchItemModel> Items { get; set; } = [];
}