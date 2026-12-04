namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Страница выдачи поиска голосований
/// </summary>
public class VoteSearchPageDbModel
{
    /// <summary>
    /// Общее число голосований, удовлетворяющих условиям (до пагинации)
    /// </summary>
    public int TotalCount { get; set; }

    /// <summary>
    /// Номер текущей страницы (с 1)
    /// </summary>
    public int Page { get; set; }

    /// <summary>
    /// Размер страницы
    /// </summary>
    public int PageSize { get; set; }

    /// <summary>
    /// Строки текущей страницы
    /// </summary>
    public IReadOnlyCollection<VoteSearchDbModel> Items { get; set; } = [];

    /// <summary>
    /// Сводка по разделам отрасли (пусто, если сводка не запрошена)
    /// </summary>
    public IReadOnlyCollection<VoteBranchSummaryDbModel> BranchSummary { get; set; } = [];
}