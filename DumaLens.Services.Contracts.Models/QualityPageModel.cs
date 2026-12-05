namespace DumaLens.Services.Contracts.Models;

/// <summary>
/// Экран качества данных: карантин, голосования без стадии, история исправлений
/// </summary>
public class QualityPageModel
{
    /// <summary>
    /// Карантинные записи импорта
    /// </summary>
    public IReadOnlyCollection<QuarantineItemModel> Quarantine { get; set; } = [];

    /// <summary>
    /// Голосования с нераспознанной стадией
    /// </summary>
    public IReadOnlyCollection<QualityVoteModel> StageUnknownVotes { get; set; } = [];

    /// <summary>
    /// История исправлений
    /// </summary>
    public IReadOnlyCollection<CorrectionModel> Corrections { get; set; } = [];
}