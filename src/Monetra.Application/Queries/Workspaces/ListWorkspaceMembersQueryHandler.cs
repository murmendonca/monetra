using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Queries.Workspaces;

public class ListWorkspaceMembersQueryHandler(
    IWorkspaceAccessService accessService,
    IWorkspaceMemberRepository memberRepository)
    : IRequestHandler<ListWorkspaceMembersQuery, Result<IReadOnlyList<WorkspaceMemberResponse>>>
{
    public async Task<Result<IReadOnlyList<WorkspaceMemberResponse>>> Handle(ListWorkspaceMembersQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<WorkspaceMemberResponse>>(access);

        var members = await memberRepository.ListByWorkspaceAsync(query.WorkspaceId, ct);
        return Result.Success<IReadOnlyList<WorkspaceMemberResponse>>(members.Select(WorkspaceMemberResponse.From).ToList());
    }
}
