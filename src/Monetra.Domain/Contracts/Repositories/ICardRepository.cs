using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface ICardRepository : IBaseRepository<Card, int>
{
    /// <summary>Cartão com o grupo carregado.</summary>
    Task<Card?> FindAsync(int workspaceId, int cardId, CancellationToken ct = default);

    Task<IReadOnlyList<Card>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default);

    /// <summary>Cartões ativos, com o grupo carregado.</summary>
    Task<IReadOnlyList<Card>> ListActiveAsync(int workspaceId, CancellationToken ct = default);
}
