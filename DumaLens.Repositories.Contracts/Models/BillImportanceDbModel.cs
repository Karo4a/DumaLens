namespace DumaLens.Repositories.Contracts.Models;

/// <summary>
/// Проекция экспертной оценки важности законопроекта
/// </summary>
public class BillImportanceDbModel
{
    /// <summary>
    /// Идентификатор законопроекта
    /// </summary>
    public Guid BillId { get; set; }

    /// <summary>
    /// Номер законопроекта
    /// </summary>
    public string BillNumber { get; set; } = string.Empty;

    /// <summary>
    /// Экспертная оценка (0–10)
    /// </summary>
    public decimal ExpertScore { get; set; }

    /// <summary>
    /// Обоснование оценки
    /// </summary>
    public string ExpertJustification { get; set; } = string.Empty;

    /// <summary>
    /// Автор оценки
    /// </summary>
    public Guid ExpertAssessedBy { get; set; }

    /// <summary>
    /// Имя автора оценки
    /// </summary>
    public string? ExpertAssessedByName { get; set; }

    /// <summary>
    /// Дата и время оценки
    /// </summary>
    public DateTimeOffset ExpertAssessedAt { get; set; }

    /// <summary>
    /// Версия методики оценки
    /// </summary>
    public string MethodologyVersion { get; set; } = string.Empty;

    /// <summary>
    /// Публичная оценка (резерв варианта B)
    /// </summary>
    public decimal? PublicScore { get; set; }

    /// <summary>
    /// Итоговый рейтинг (резерв варианта B)
    /// </summary>
    public decimal? FinalScore { get; set; }

    /// <summary>
    /// Число пользовательских оценок (резерв варианта B)
    /// </summary>
    public int? VotesCount { get; set; }

    /// <summary>
    /// Дата создания оценки
    /// </summary>
    public DateTimeOffset CreatedAt { get; set; }
}