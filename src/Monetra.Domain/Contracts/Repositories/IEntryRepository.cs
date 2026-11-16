using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface IEntryRepository : IBaseRepository<Entry, int>
{
    /// <summary>Lançamento com o mês e o grupo carregados.</summary>
    Task<Entry?> FindAsync(int workspaceId, int entryId, CancellationToken ct = default);

    Task<int> CountPaidInstallmentsAsync(int planId, CancellationToken ct = default);
}
