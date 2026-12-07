using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Duplicates;

public class UndoDismissDuplicateCommandHandler(IWorkspaceAccessService accessService, IDuplicateDismissalRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<UndoDismissDuplicateCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(UndoDismissDuplicateCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var dismissal = await repository.FindAsync(command.WorkspaceId, command.DismissalId, ct);
        if (dismissal is null)
            return Result.NotFound<bool>("Marcação não encontrada.");

        repository.Remove(dismissal);
        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
