namespace DumaLens.Api.Models.Tags;

/// <summary>
/// Экран качества данных
/// </summary>
public class QualityPageApiModel
{
    /// <summary>
    /// Карантинные записи
    /// </summary>
    public IReadOnlyCollection<QuarantineItemApiModel> Quarantine { get; set; } = [];

    /// <summary>
    /// Голосования с нераспознанной стадией
    /// </summary>
    public IReadOnlyCollection<QualityVoteApiModel> StageUnknownVotes { get; set; } = [];

    /// <summary>
    /// История исправлений
    /// </summary>
    public IReadOnlyCollection<CorrectionApiModel> Corrections { get; set; } = [];
}