using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Queries.Invitations;

public class ListInvitationsQueryHandler(
    IWorkspaceAccessService accessService,
    IInvitationRepository invitationRepository,
    TimeProvider timeProvider)
    : IRequestHandler<ListInvitationsQuery, Result<IReadOnlyList<InvitationResponse>>>
{
    public async Task<Result<IReadOnlyList<InvitationResponse>>> Handle(ListInvitationsQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Owner, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<InvitationResponse>>(access);

        var pending = await invitationRepository.ListPendingAsync(query.WorkspaceId, timeProvider.GetUtcNow().UtcDateTime, ct);
        return Result.Success<IReadOnlyList<InvitationResponse>>(pending.Select(InvitationResponse.From).ToList());
    }
}
