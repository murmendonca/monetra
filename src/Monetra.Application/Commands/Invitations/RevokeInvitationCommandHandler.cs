using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Invitations;

public class RevokeInvitationCommandHandler(
    IWorkspaceAccessService accessService,
    IInvitationRepository invitationRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<RevokeInvitationCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RevokeInvitationCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Owner, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var invitation = await invitationRepository.FindAsync(command.WorkspaceId, command.InvitationId, ct);
        if (invitation is null)
            return Result.NotFound<bool>("Convite não encontrado.");

        invitation.Revoke(timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
