using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Members;

public class ChangeMemberRoleCommandHandler(
    IWorkspaceAccessService accessService,
    IWorkspaceMemberRepository memberRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<ChangeMemberRoleCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ChangeMemberRoleCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Owner, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var member = await memberRepository.FindAsync(command.WorkspaceId, command.UserId, ct);
        if (member is null)
            return Result.NotFound<bool>("Membro não encontrado.");

        member.ChangeRole(command.Role);
        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
