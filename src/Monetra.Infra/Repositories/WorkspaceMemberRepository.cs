using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Models.Workspaces;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class WorkspaceMemberRepository(AppDbContext context)
    : BaseRepository<WorkspaceMember, int>(context), IWorkspaceMemberRepository
{
    public Task<WorkspaceMember?> FindAsync(int workspaceId, Guid userId, CancellationToken ct = default) =>
        DbSet.FirstOrDefaultAsync(m => m.WorkspaceId == workspaceId && m.UserId == userId, ct);

    public Task<bool> IsEmailMemberAsync(int workspaceId, string email, CancellationToken ct = default) =>
        (from m in DbSet
         join p in Context.Profiles on m.UserId equals p.Id
         where m.WorkspaceId == workspaceId && p.Email == email
         select m.Id).AnyAsync(ct);

    public Task<bool> UserHasAnyWorkspaceAsync(Guid userId, CancellationToken ct = default) =>
        DbSet.AnyAsync(m => m.UserId == userId, ct);

    public async Task<IReadOnlyList<WorkspaceMemberSummary>> ListByWorkspaceAsync(int workspaceId, CancellationToken ct = default) =>
        await (
                from m in DbSet.AsNoTracking()
                join p in Context.Profiles.AsNoTracking() on m.UserId equals p.Id
                where m.WorkspaceId == workspaceId
                orderby m.Role descending, p.DisplayName
                select new WorkspaceMemberSummary(m.UserId, p.DisplayName, p.Email, m.Role, m.CreatedAt))
            .ToListAsync(ct);
}
