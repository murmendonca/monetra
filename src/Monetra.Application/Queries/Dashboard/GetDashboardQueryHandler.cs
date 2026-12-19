using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Queries.Dashboard;

public class GetDashboardQueryHandler(
    IWorkspaceAccessService accessService,
    IEntryRepository entryRepository,
    IMonthRepository monthRepository,
    TimeProvider timeProvider)
    : IRequestHandler<GetDashboardQuery, Result<DashboardResponse>>
{
    public async Task<Result<DashboardResponse>> Handle(GetDashboardQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<DashboardResponse>(access);

        DateOnly from, to;
        if (query is { FromYear: int fy, FromMonth: int fm, ToYear: int ty, ToMonth: int tm })
        {
            from = new DateOnly(fy, fm, 1);
            to = new DateOnly(ty, tm, 1);
        }
        else
        {
            var today = BusinessCalendar.Today(timeProvider);
            to = new DateOnly(today.Year, today.Month, 1);
            from = to.AddMonths(-11);
        }

        var facts = await entryRepository.ListFactsAsync(query.WorkspaceId, from, to, ct);
        var categoryFacts = await entryRepository.ListCategoryFactsAsync(query.WorkspaceId, from, to, ct);
        var available = await monthRepository.GetRangeAsync(query.WorkspaceId, ct);
        var savedBefore = await entryRepository.SumSavedReserveAsync(query.WorkspaceId, from, ct);

        return Result.Success(DashboardResponse.Build(from, to, available, facts, categoryFacts, savedBefore));
    }
}
