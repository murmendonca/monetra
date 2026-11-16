using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Entries;

public class SetEntryPaidCommandHandler(
    IWorkspaceAccessService accessService,
    IEntryRepository entryRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<SetEntryPaidCommand, Result<EntryResponse>>
{
    public async Task<Result<EntryResponse>> Handle(SetEntryPaidCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<EntryResponse>(access);

        var entry = await entryRepository.FindAsync(command.WorkspaceId, command.EntryId, ct);
        if (entry is null)
            return Result.NotFound<EntryResponse>("Lançamento não encontrado.");

        var today = BusinessCalendar.Today(timeProvider);

        if (command.Paid)
            entry.MarkPaid(command.PaidOn ?? today, currentUser.UserId);
        else
            entry.MarkUnpaid(currentUser.UserId);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(EntryResponse.From(entry, today));
    }
}
