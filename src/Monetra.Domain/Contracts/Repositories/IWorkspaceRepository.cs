using Monetra.Domain.Entities;
using Monetra.Domain.Models.Workspaces;

namespace Monetra.Domain.Contracts.Repositories;

public interface IWorkspaceRepository : IBaseRepository<Workspace, int>
{
    Task<IReadOnlyList<WorkspaceSummary>> ListForUserAsync(Guid userId, CancellationToken ct = default);
}
