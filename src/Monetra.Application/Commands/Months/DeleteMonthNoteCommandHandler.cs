using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Months;

public class DeleteMonthNoteCommandHandler(
    IWorkspaceAccessService accessService,
    IMonthRepository monthRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteMonthNoteCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeleteMonthNoteCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var month = await monthRepository.FindWithNotesAsync(command.WorkspaceId, command.MonthId, ct);
        if (month is null || month.Notes.All(n => n.Id != command.NoteId))
            return Result.NotFound<bool>("Anotação não encontrada.");

        month.RemoveNote(command.NoteId);
        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
