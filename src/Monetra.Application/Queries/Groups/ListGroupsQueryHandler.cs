using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Queries.Groups;

public class ListGroupsQueryHandler(IWorkspaceAccessService accessService, IGroupRepository groupRepository)
    : IRequestHandler<ListGroupsQuery, Result<IReadOnlyList<GroupResponse>>>
{
    public async Task<Result<IReadOnlyList<GroupResponse>>> Handle(ListGroupsQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<GroupResponse>>(access);

        var groups = await groupRepository.ListByWorkspaceAsync(query.WorkspaceId, ct);
        return Result.Success<IReadOnlyList<GroupResponse>>(groups.Select(GroupResponse.From).ToList());
    }
}
