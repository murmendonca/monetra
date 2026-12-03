using Monetra.Domain.Entities;

namespace Monetra.Domain.Contracts.Repositories;

public interface IPushSubscriptionRepository : IBaseRepository<PushSubscription, int>
{
    Task<PushSubscription?> FindByEndpointAsync(string endpoint, CancellationToken ct = default);

    /// <summary>Aparelhos que ainda não receberam o aviso no dia informado.</summary>
    Task<IReadOnlyList<PushSubscription>> ListPendingForAsync(DateOnly day, CancellationToken ct = default);
}
