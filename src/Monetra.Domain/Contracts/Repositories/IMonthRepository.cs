using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface IMonthRepository : IBaseRepository<Month, int>
{
    /// <summary>Mês com lançamentos (e o grupo de cada lançamento) carregados.</summary>
    Task<Month?> FindByReferenceAsync(int workspaceId, DateOnly reference, CancellationToken ct = default);

    Task<Month?> FindAsync(int workspaceId, int monthId, CancellationToken ct = default);

    Task<bool> ExistsAsync(int workspaceId, DateOnly reference, CancellationToken ct = default);
}
