using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Recurrences;

public class UpdateRecurrenceCommandHandler(
    IWorkspaceAccessService accessService,
    IGroupRepository groupRepository,
    IRecurrenceRepository recurrenceRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateRecurrenceCommand, Result<RecurrenceResponse>>
{
    public async Task<Result<RecurrenceResponse>> Handle(UpdateRecurrenceCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<RecurrenceResponse>(access);

        var recurrence = await recurrenceRepository.FindAsync(command.WorkspaceId, command.RecurrenceId, ct);
        if (recurrence is null)
            return Result.NotFound<RecurrenceResponse>("Recorrência não encontrada.");

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<RecurrenceResponse>("Grupo não encontrado.");

        recurrence.Update(group, command.Description, command.Amount, command.DueDay, command.Notes);

        var today = BusinessCalendar.Today(timeProvider);
        var currentMonth = MonthMath.FirstDay(today.Year, today.Month);

        if (command.ApplyToPendingEntries)
        {
            foreach (var entry in await entryGenerator.PendingEntriesAsync(recurrence, currentMonth, ct))
                entry.Update(group, recurrence.Description, recurrence.Amount, recurrence.DueDay, recurrence.Notes, currentUser.UserId);
        }

        await unitOfWork.CommitAsync(ct);
        return Result.Success(RecurrenceResponse.From(recurrence, currentMonth));
    }
}
