using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Duplicates;

public class DismissDuplicateCommandHandler(IWorkspaceAccessService accessService, IDuplicateDismissalRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<DismissDuplicateCommand, Result<DuplicateDismissalResponse>>
{
    public async Task<Result<DuplicateDismissalResponse>> Handle(DismissDuplicateCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<DuplicateDismissalResponse>(access);

        var key = DuplicateDismissal.ValidateKey(command.Key);

        // Marcar duas vezes (dois aparelhos, clique duplo) não é erro: devolve o que já existe.
        var existing = await repository.FindByKeyAsync(command.WorkspaceId, key, ct);
        if (existing is not null)
            return Result.Success(DuplicateDismissalResponse.From(existing));

        var dismissal = new DuplicateDismissal(command.WorkspaceId, key);
        await repository.AddAsync(dismissal, ct);
        await unitOfWork.CommitAsync(ct);
        return Result.Success(DuplicateDismissalResponse.From(dismissal));
    }
}
