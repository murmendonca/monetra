using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Workspaces;

public class DeleteWorkspaceCommandHandler(
    IWorkspaceAccessService accessService,
    IWorkspaceRepository workspaceRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteWorkspaceCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteWorkspaceCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Owner, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var workspace = await workspaceRepository.GetByIdAsync(command.WorkspaceId, ct);
        if (workspace is null)
            return Result.NotFound<bool>(WorkspaceAccessService.NotFoundMessage);

        // Os dados do espaço saem junto pelo ON DELETE CASCADE das chaves estrangeiras.
        workspaceRepository.Remove(workspace);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(true);
    }
}
