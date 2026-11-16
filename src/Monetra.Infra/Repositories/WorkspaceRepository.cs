using Microsoft.EntityFrameworkCore;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Models.Workspaces;
using Monetra.Infra.Context;

namespace Monetra.Infra.Repositories;

public class WorkspaceRepository(AppDbContext context) : BaseRepository<Workspace, int>(context), IWorkspaceRepository
{
    public async Task<IReadOnlyList<WorkspaceSummary>> ListForUserAsync(Guid userId, CancellationToken ct = default) =>
        await Context.WorkspaceMembers
            .AsNoTracking()
            .Where(m => m.UserId == userId)
            .OrderBy(m => m.Workspace!.CreatedAt)
            .Select(m => new WorkspaceSummary(m.WorkspaceId, m.Workspace!.Name, m.Role, m.Workspace.Members.Count))
            .ToListAsync(ct);
}
