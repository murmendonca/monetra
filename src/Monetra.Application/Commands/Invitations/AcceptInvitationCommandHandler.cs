using MediatR;
using Monetra.Application.Responses;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Invitations;

public class AcceptInvitationCommandHandler(
    IInvitationRepository invitationRepository,
    IWorkspaceMemberRepository memberRepository,
    IWorkspaceRepository workspaceRepository,
    IProfileRepository profileRepository,
    IInvitationTokenService tokenService,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<AcceptInvitationCommand, Result<WorkspaceResponse>>
{
    public const string InvalidMessage = "Este convite não é válido ou já expirou. Peça um novo convite.";

    public async Task<Result<WorkspaceResponse>> Handle(AcceptInvitationCommand command, CancellationToken ct)
    {
        var invitation = await invitationRepository.FindByTokenHashAsync(tokenService.Hash(command.Token), ct);
        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (invitation is null || !invitation.IsPending(now))
            return Result.NotFound<WorkspaceResponse>(InvalidMessage);

        var email = currentUser.Email.Trim().ToLowerInvariant();
        if (!string.Equals(email, invitation.Email, StringComparison.Ordinal))
            return Result.Forbidden<WorkspaceResponse>(
                $"Este convite foi enviado para {invitation.Email}. Entre com essa conta para aceitar.");

        var userId = currentUser.UserId;

        // Primeiro acesso de quem acabou de criar a conta pelo convite: garante o perfil.
        if (await profileRepository.GetByIdAsync(userId, ct) is null)
            await profileRepository.AddAsync(new Profile(userId, currentUser.Email, displayName: null), ct);

        if (await memberRepository.FindAsync(invitation.WorkspaceId, userId, ct) is null)
            await memberRepository.AddAsync(new WorkspaceMember(invitation.WorkspaceId, userId, invitation.Role), ct);

        invitation.Accept(userId, now);
        await unitOfWork.CommitAsync(ct);

        var workspace = (await workspaceRepository.ListForUserAsync(userId, ct)).First(w => w.Id == invitation.WorkspaceId);
        return Result.Success(WorkspaceResponse.From(workspace));
    }
}
