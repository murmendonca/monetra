using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface IMonthRepository : IBaseRepository<Month, int>
{
    /// <summary>Mês com lançamentos (e o grupo de cada lançamento) e anotações carregados.</summary>
    Task<Month?> FindByReferenceAsync(int workspaceId, DateOnly reference, CancellationToken ct = default);

    Task<Month?> FindAsync(int workspaceId, int monthId, CancellationToken ct = default);

    /// <summary>Mês com as anotações carregadas.</summary>
    Task<Month?> FindWithNotesAsync(int workspaceId, int monthId, CancellationToken ct = default);

    /// <summary>Meses abertos (não fechados) a partir da referência, com os lançamentos carregados.</summary>
    Task<IReadOnlyList<Month>> ListOpenFromAsync(int workspaceId, DateOnly fromReference, CancellationToken ct = default);

    /// <summary>Primeiro e último mês abertos no espaço (nulo se não há nenhum).</summary>
    Task<(DateOnly First, DateOnly Last)?> GetRangeAsync(int workspaceId, CancellationToken ct = default);

    Task<bool> ExistsAsync(int workspaceId, DateOnly reference, CancellationToken ct = default);

    /// <summary>Meses já abertos no espaço: referência e se está fechado.</summary>
    Task<IReadOnlyDictionary<DateOnly, bool>> ListReferencesAsync(int workspaceId, CancellationToken ct = default);

    /// <summary>Todos os meses do espaço com lançamentos, compras e anotações, rastreados para serem apagados.</summary>
    Task<IReadOnlyList<Month>> ListAllForRemovalAsync(int workspaceId, CancellationToken ct = default);
}
