using DumaLens.Entities;
using DumaLens.Repositories.Contracts.Models;

namespace DumaLens.Repositories.ReadRepositories;

/// <summary>
/// Общая проекция экспертной важности для карточки законопроекта и рабочего места
/// </summary>
internal static class BillImportanceProjection
{
    /// <summary>
    /// Проецирует важность с подписью автора (подзапрос по <see cref="User"/>)
    /// </summary>
    public static IQueryable<BillImportanceDbModel> ToDbModel(this IQueryable<BillImportance> source, IQueryable<User> users)
        => source.Select(x => new BillImportanceDbModel
        {
            BillId = x.BillId,
            BillNumber = x.Bill.Number,
            ExpertScore = x.ExpertScore,
            ExpertJustification = x.ExpertJustification,
            ExpertAssessedBy = x.ExpertAssessedBy,
            ExpertAssessedByName = users.Where(u => u.Id == x.ExpertAssessedBy).Select(u => u.Name).FirstOrDefault(),
            ExpertAssessedAt = x.ExpertAssessedAt,
            MethodologyVersion = x.MethodologyVersion,
            PublicScore = x.PublicScore,
            FinalScore = x.FinalScore,
            VotesCount = x.VotesCount,
            CreatedAt = x.CreatedAt,
        });
}