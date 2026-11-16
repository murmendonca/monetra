using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Members;

public class RemoveMemberCommandHandler(
    IWorkspaceAccessService accessService,
    IWorkspaceMemberRepository memberRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork)
    : IRequestHandler<RemoveMemberCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(RemoveMemberCommand command, CancellationToken ct)
    {
        var leaving = command.UserId == currentUser.UserId;

        // Sair: qualquer membro. Remover outra pessoa: só o dono.
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, leaving ? WorkspaceRole.Viewer : WorkspaceRole.Owner, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var member = await memberRepository.FindAsync(command.WorkspaceId, command.UserId, ct);
        if (member is null)
            return Result.NotFound<bool>("Membro não encontrado.");

        if (member.IsOwner)
            return Result.Failure<bool>("O dono não pode sair nem ser removido do espaço.");

        memberRepository.Remove(member);
        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
