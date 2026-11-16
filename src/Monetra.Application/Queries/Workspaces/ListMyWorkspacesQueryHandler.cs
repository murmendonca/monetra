using MediatR;
using Monetra.Application.Responses;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Models;

namespace Monetra.Application.Queries.Workspaces;

public class ListMyWorkspacesQueryHandler(IWorkspaceRepository workspaceRepository, ICurrentUserService currentUser)
    : IRequestHandler<ListMyWorkspacesQuery, Result<IReadOnlyList<WorkspaceResponse>>>
{
    public async Task<Result<IReadOnlyList<WorkspaceResponse>>> Handle(ListMyWorkspacesQuery query, CancellationToken ct)
    {
        var workspaces = await workspaceRepository.ListForUserAsync(currentUser.UserId, ct);
        return Result.Success<IReadOnlyList<WorkspaceResponse>>(workspaces.Select(WorkspaceResponse.From).ToList());
    }
}
