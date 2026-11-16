using Monetra.Domain.Entities;
using Monetra.Domain.Models.Workspaces;

namespace Monetra.Domain.Contracts.Repositories;

public interface IInvitationRepository : IBaseRepository<Invitation, int>
{
    /// <summary>Convite pelo hash do token, com o espaço carregado.</summary>
    Task<Invitation?> FindByTokenHashAsync(string tokenHash, CancellationToken ct = default);

    Task<Invitation?> FindAsync(int workspaceId, int invitationId, CancellationToken ct = default);

    /// <summary>Convite ainda não aceito para o e-mail no espaço (pendente, expirado ou revogado).</summary>
    Task<Invitation?> FindOpenByEmailAsync(int workspaceId, string email, CancellationToken ct = default);

    Task<IReadOnlyList<InvitationSummary>> ListPendingAsync(int workspaceId, DateTime utcNow, CancellationToken ct = default);
}
