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
    ICategoryRepository categoryRepository,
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

        var (categoryFound, category) = await CategoryLookup.FindAsync(categoryRepository, command.WorkspaceId, command.CategoryId, ct);
        if (!categoryFound)
            return Result.Failure<RecurrenceResponse>(CategoryLookup.NotFound);

        var recurrence = await recurrenceRepository.FindAsync(command.WorkspaceId, command.RecurrenceId, ct);
        if (recurrence is null)
            return Result.NotFound<RecurrenceResponse>("Recorrência não encontrada.");

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<RecurrenceResponse>("Grupo não encontrado.");

        recurrence.Update(group, command.Description, command.Amount, command.DueDay, command.Notes);
        recurrence.SetCategory(category);

        var today = BusinessCalendar.Today(timeProvider);
        var currentMonth = MonthMath.FirstDay(today.Year, today.Month);

        if (command.ApplyToPendingEntries)
        {
            var from = command is { FromYear: int year, FromMonth: int month } ? MonthMath.FirstDay(year, month) : currentMonth;
            foreach (var entry in await entryGenerator.PendingEntriesAsync(recurrence, from, ct))
            {
                entry.Update(group, recurrence.Description, recurrence.Amount, recurrence.DueDay, recurrence.Notes, currentUser.UserId);
                entry.SetCategory(category, currentUser.UserId);
            }
        }

        await unitOfWork.CommitAsync(ct);
        return Result.Success(RecurrenceResponse.From(recurrence, currentMonth));
    }
}
