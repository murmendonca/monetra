using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Months;

public class CreateMonthNoteCommandHandler(
    IWorkspaceAccessService accessService,
    IMonthRepository monthRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateMonthNoteCommand, Result<MonthNoteResponse>>
{
    public async Task<Result<MonthNoteResponse>> Handle(CreateMonthNoteCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<MonthNoteResponse>(access);

        var month = await monthRepository.FindWithNotesAsync(command.WorkspaceId, command.MonthId, ct);
        if (month is null)
            return Result.NotFound<MonthNoteResponse>("Mês não encontrado.");

        var note = month.AddNote(command.Title, command.Content, currentUser.UserId);
        await unitOfWork.CommitAsync(ct);
        return Result.Success(MonthNoteResponse.From(note));
    }
}
