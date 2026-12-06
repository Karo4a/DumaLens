using DumaLens.Entities.Contracts;

namespace DumaLens.Entities;

/// <summary>
/// Экспертная оценка важности законопроекта
/// </summary>
/// <remarks>
/// Одна активная оценка на законопроект: ключ — <see cref="BillId"/>, пересмотр обновляет строку,
/// прежнее значение сохраняется в журнале аудита (17-roles-design.md, §6).
/// Пользовательские оценки и итоговый рейтинг варианта B зарезервированы полями
/// <see cref="PublicScore"/>, <see cref="FinalScore"/>, <see cref="VotesCount"/> и в Э12 не заполняются.
/// </remarks>
public class BillImportance : IEntityWithAudit
{
    /// <summary>
    /// Идентификатор законопроекта (первичный ключ)
    /// </summary>
    public Guid BillId { get; set; }

    /// <summary>
    /// Экспертная оценка важности (0–10 с шагом 0,5)
    /// </summary>
    public decimal ExpertScore { get; set; }

    /// <summary>
    /// Обоснование экспертной оценки (обязательно)
    /// </summary>
    public string ExpertJustification { get; set; } = string.Empty;

    /// <summary>
    /// Автор экспертной оценки
    /// </summary>
    public Guid ExpertAssessedBy { get; set; }

    /// <summary>
    /// Дата и время экспертной оценки
    /// </summary>
    public DateTimeOffset ExpertAssessedAt { get; set; }

    /// <summary>
    /// Версия методики оценки
    /// </summary>
    public string MethodologyVersion { get; set; } = string.Empty;

    /// <summary>
    /// Публичная оценка пользователей 1–5 (резерв варианта B, в Э12 null)
    /// </summary>
    public decimal? PublicScore { get; set; }

    /// <summary>
    /// Итоговый рейтинг с учётом публичных оценок (резерв варианта B, в Э12 null)
    /// </summary>
    public decimal? FinalScore { get; set; }

    /// <summary>
    /// Число пользовательских оценок (резерв варианта B, в Э12 null)
    /// </summary>
    public int? VotesCount { get; set; }

    /// <inheritdoc cref="IEntityWithAudit.CreatedAt"/>
    public DateTimeOffset CreatedAt { get; set; }

    /// <inheritdoc cref="IEntityWithAudit.UpdatedAt"/>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>
    /// Законопроект
    /// </summary>
    public Bill Bill { get; set; } = null!;
}