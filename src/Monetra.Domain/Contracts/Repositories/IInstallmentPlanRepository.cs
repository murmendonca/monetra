using Monetra.Domain.Entities;
using Monetra.Domain.Models.Installments;

namespace Monetra.Domain.Contracts.Repositories;

public interface IInstallmentPlanRepository : IBaseRepository<InstallmentPlan, int>
{
    Task<InstallmentPlan?> FindAsync(int workspaceId, int planId, CancellationToken ct = default);

    /// <summary>Parcelamentos do espaço com o grupo e o progresso (parcelas pagas) calculados.</summary>
    Task<IReadOnlyList<InstallmentPlanProgress>> ListWithProgressAsync(int workspaceId, CancellationToken ct = default);

    /// <summary>Candidatos a ter parcela no mês (já começaram); o filtro fino é do domínio.</summary>
    Task<IReadOnlyList<InstallmentPlan>> ListStartedByAsync(int workspaceId, DateOnly reference, CancellationToken ct = default);

    /// <summary>Todos os parcelamentos do espaço, rastreados para serem apagados.</summary>
    Task<IReadOnlyList<InstallmentPlan>> ListAllForRemovalAsync(int workspaceId, CancellationToken ct = default);
}
