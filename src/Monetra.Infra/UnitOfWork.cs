using Monetra.Domain.Contracts;
using Monetra.Infra.Context;

namespace Monetra.Infra;

public sealed class UnitOfWork(AppDbContext context) : IUnitOfWork
{
    public Task<int> CommitAsync(CancellationToken ct = default) => context.SaveChangesAsync(ct);
}
