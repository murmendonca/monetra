using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface IGroupRepository : IBaseRepository<Group, int>
{
    Task<Group?> FindAsync(int workspaceId, int groupId, CancellationToken ct = default);

    Task<IReadOnlyList<Group>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default);

    /// <summary>Mesma lista, rastreada pelo contexto para ser alterada (ex.: reordenar).</summary>
    Task<IReadOnlyList<Group>> ListTrackedByWorkspaceAsync(int workspaceId, CancellationToken ct = default);

    /// <summary>Quantos lançamentos (de todos os meses), fixos, parcelamentos e cartões estão no grupo.</summary>
    Task<GroupUsage> CountUsageAsync(int groupId, CancellationToken ct = default);

    /// <summary>Passa tudo o que está no grupo <paramref name="fromGroupId"/> para <paramref name="target"/> (antes de excluí-lo).</summary>
    Task MoveContentsAsync(int fromGroupId, Group target, CancellationToken ct = default);
}

/// <summary>O que está ligado a um grupo.</summary>
public record GroupUsage(int Entries, int Recurrences, int InstallmentPlans, int Cards)
{
    public bool IsEmpty => Entries + Recurrences + InstallmentPlans + Cards == 0;
}
