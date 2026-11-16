using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Queries.Recurrences;

public class ListRecurrencesQueryHandler(
    IWorkspaceAccessService accessService,
    IRecurrenceRepository recurrenceRepository,
    TimeProvider timeProvider)
    : IRequestHandler<ListRecurrencesQuery, Result<IReadOnlyList<RecurrenceResponse>>>
{
    public async Task<Result<IReadOnlyList<RecurrenceResponse>>> Handle(ListRecurrencesQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<RecurrenceResponse>>(access);

        var today = BusinessCalendar.Today(timeProvider);
        var currentMonth = MonthMath.FirstDay(today.Year, today.Month);
        var recurrences = await recurrenceRepository.ListByWorkspaceAsync(query.WorkspaceId, ct);

        return Result.Success<IReadOnlyList<RecurrenceResponse>>(
            recurrences.Select(r => RecurrenceResponse.From(r, currentMonth)).ToList());
    }
}
