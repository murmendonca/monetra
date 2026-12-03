using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Recurrences;

public class CreateRecurrenceCommandHandler(
    IWorkspaceAccessService accessService,
    ICategoryRepository categoryRepository,
    IGroupRepository groupRepository,
    IRecurrenceRepository recurrenceRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<CreateRecurrenceCommand, Result<RecurrenceResponse>>
{
    public async Task<Result<RecurrenceResponse>> Handle(CreateRecurrenceCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<RecurrenceResponse>(access);

        var (categoryFound, category) = await CategoryLookup.FindAsync(categoryRepository, command.WorkspaceId, command.CategoryId, ct);
        if (!categoryFound)
            return Result.Failure<RecurrenceResponse>(CategoryLookup.NotFound);

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<RecurrenceResponse>("Grupo não encontrado.");

        var recurrence = new Recurrence(group, command.Description, command.Amount, command.DueDay, command.Notes,
            MonthMath.FirstDay(command.StartYear, command.StartMonth), currentUser.UserId);
        recurrence.SetCategory(category);
        // "Repetir por X meses": já nasce com o último mês definido, antes de lançar nos meses abertos.
        if (command.Months is int months)
            recurrence.EndAfter(recurrence.StartMonth.AddMonths(months - 1));

        await recurrenceRepository.AddAsync(recurrence, ct);
        await entryGenerator.ApplyToOpenMonthsAsync(recurrence, currentUser.UserId, ct);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(RecurrenceResponse.From(recurrence, CurrentMonth()));
    }

    private DateOnly CurrentMonth()
    {
        var today = BusinessCalendar.Today(timeProvider);
        return MonthMath.FirstDay(today.Year, today.Month);
    }
}
