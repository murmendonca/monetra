using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Models.Workspaces;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class InvitationRepository(AppDbContext context) : BaseRepository<Invitation, int>(context), IInvitationRepository
{
    public Task<Invitation?> FindByTokenHashAsync(string tokenHash, CancellationToken ct = default) =>
        DbSet.Include(i => i.Workspace).FirstOrDefaultAsync(i => i.TokenHash == tokenHash, ct);

    public Task<Invitation?> FindAsync(int workspaceId, int invitationId, CancellationToken ct = default) =>
        DbSet.Include(i => i.Workspace).FirstOrDefaultAsync(i => i.WorkspaceId == workspaceId && i.Id == invitationId, ct);

    public Task<Invitation?> FindOpenByEmailAsync(int workspaceId, string email, CancellationToken ct = default) =>
        DbSet.Where(i => i.WorkspaceId == workspaceId && i.Email == email && i.AcceptedAt == null)
            .OrderByDescending(i => i.CreatedAt)
            .FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<InvitationSummary>> ListPendingAsync(int workspaceId, DateTime utcNow, CancellationToken ct = default) =>
        await (
                from i in DbSet.AsNoTracking()
                join p in Context.Profiles.AsNoTracking() on i.InvitedBy equals p.Id
                where i.WorkspaceId == workspaceId && i.AcceptedAt == null && i.RevokedAt == null && i.ExpiresAt > utcNow
                orderby i.CreatedAt descending
                select new InvitationSummary(i.Id, i.Email, i.Role, i.ExpiresAt, p.DisplayName, i.CreatedAt))
            .ToListAsync(ct);
}
