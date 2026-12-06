using DumaLens.Context.Contracts;
using DumaLens.Entities;
using DumaLens.Repositories.Contracts.Models;
using DumaLens.Repositories.Contracts.ReadRepositories;
using Microsoft.EntityFrameworkCore;

namespace DumaLens.Repositories.ReadRepositories;

/// <inheritdoc cref="IBillImportanceReadRepository"/>
public class BillImportanceReadRepository : IBillImportanceReadRepository, IRepositoryAnchor
{
    private readonly IReader reader;

    /// <summary>
    /// Конструктор
    /// </summary>
    public BillImportanceReadRepository(IReader reader)
    {
        this.reader = reader;
    }

    Task<BillImportanceDbModel?> IBillImportanceReadRepository.GetByBillId(Guid billId, CancellationToken cancellationToken)
        => reader.Read<BillImportance>()
            .Where(x => x.BillId == billId)
            .ToDbModel(reader.Read<User>())
            .FirstOrDefaultAsync(cancellationToken);
}