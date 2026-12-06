using DumaLens.Repositories.Contracts.Models;

namespace DumaLens.Repositories.Contracts.ReadRepositories;

/// <summary>
/// Репозиторий чтения экспертной важности законопроектов
/// </summary>
public interface IBillImportanceReadRepository
{
    /// <summary>
    /// Возвращает экспертную оценку законопроекта (null — оценки нет)
    /// </summary>
    Task<BillImportanceDbModel?> GetByBillId(Guid billId, CancellationToken cancellationToken);
}