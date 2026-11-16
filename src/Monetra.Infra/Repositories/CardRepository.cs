using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class CardRepository(AppDbContext context) : BaseRepository<Card, int>(context), ICardRepository
{
    public Task<Card?> FindAsync(int workspaceId, int cardId, CancellationToken ct = default) =>
        DbSet.Include(c => c.Group).FirstOrDefaultAsync(c => c.WorkspaceId == workspaceId && c.Id == cardId, ct);

    public async Task<IReadOnlyList<Card>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.AsNoTracking().Include(c => c.Group)
            .Where(c => c.WorkspaceId == workspaceId)
            .OrderByDescending(c => c.Active).ThenBy(c => c.DueDay).ThenBy(c => c.Name)
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Card>> ListActiveAsync(int workspaceId, CancellationToken ct = default) =>
        await DbSet.Include(c => c.Group)
            .Where(c => c.WorkspaceId == workspaceId && c.Active)
            .ToListAsync(ct);
}
