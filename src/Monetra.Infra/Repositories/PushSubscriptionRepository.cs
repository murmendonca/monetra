using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class PushSubscriptionRepository(AppDbContext context) : BaseRepository<PushSubscription, int>(context), IPushSubscriptionRepository
{
    public Task<PushSubscription?> FindByEndpointAsync(string endpoint, CancellationToken ct = default) =>
        DbSet.FirstOrDefaultAsync(s => s.Endpoint == endpoint, ct);

    public async Task<IReadOnlyList<PushSubscription>> ListPendingForAsync(DateOnly day, CancellationToken ct = default) =>
        await DbSet.Where(s => s.LastNotifiedOn == null || s.LastNotifiedOn < day).ToListAsync(ct);
}
