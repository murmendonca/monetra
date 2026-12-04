using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface IRecurrenceRepository : IBaseRepository<Recurrence, int>
{
    Task<Recurrence?> FindAsync(int workspaceId, int recurrenceId, CancellationToken ct = default);

    /// <summary>Todas as recorrências do espaço, com o grupo carregado.</summary>
    Task<IReadOnlyList<Recurrence>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default);

    /// <summary>Todos os fixos do espaço, rastreados para serem apagados.</summary>
    Task<IReadOnlyList<Recurrence>> ListAllForRemovalAsync(int workspaceId, CancellationToken ct = default);

    /// <summary>Recorrências que se aplicam ao mês (início ≤ mês ≤ fim), com o grupo carregado.</summary>
    Task<IReadOnlyList<Recurrence>> ListApplicableAsync(int workspaceId, DateOnly reference, CancellationToken ct = default);
}
