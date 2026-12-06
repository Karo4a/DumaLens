namespace DumaLens.Api.Models.Bills;

/// <summary>
/// Экспертная важность законопроекта
/// </summary>
public class ImportanceApiModel
{
    /// <summary>
    /// Номер законопроекта
    /// </summary>
    public string BillNumber { get; set; } = string.Empty;

    /// <summary>
    /// Экспертная оценка (0–10, шаг 0,5); null — оценки нет
    /// </summary>
    public decimal? ExpertScore { get; set; }

    /// <summary>
    /// Обоснование оценки
    /// </summary>
    public string? ExpertJustification { get; set; }

    /// <summary>
    /// Автор оценки
    /// </summary>
    public Guid? ExpertAssessedBy { get; set; }

    /// <summary>
    /// Имя автора оценки
    /// </summary>
    public string? ExpertAssessedByName { get; set; }

    /// <summary>
    /// Дата и время оценки
    /// </summary>
    public DateTimeOffset? ExpertAssessedAt { get; set; }

    /// <summary>
    /// Версия методики оценки
    /// </summary>
    public string? MethodologyVersion { get; set; }

    /// <summary>
    /// Публичная оценка (резерв варианта B, всегда null в Э12)
    /// </summary>
    public decimal? PublicScore { get; set; }

    /// <summary>
    /// Итоговый рейтинг (резерв варианта B, всегда null в Э12)
    /// </summary>
    public decimal? FinalScore { get; set; }

    /// <summary>
    /// Число пользовательских оценок (резерв варианта B, всегда null в Э12)
    /// </summary>
    public int? VotesCount { get; set; }
}