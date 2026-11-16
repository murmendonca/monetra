using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Entries;

public class DeleteEntryCommandHandler(
    IWorkspaceAccessService accessService,
    IEntryRepository entryRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteEntryCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteEntryCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var entry = await entryRepository.FindAsync(command.WorkspaceId, command.EntryId, ct);
        if (entry is null)
            return Result.NotFound<bool>("Lançamento não encontrado.");

        entry.Month!.EnsureOpen();
        entryRepository.Remove(entry);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(true);
    }
}
