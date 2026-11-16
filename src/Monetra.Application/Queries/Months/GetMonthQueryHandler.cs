using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Queries.Months;

public class GetMonthQueryHandler(
    IWorkspaceAccessService accessService,
    IMonthRepository monthRepository,
    TimeProvider timeProvider)
    : IRequestHandler<GetMonthQuery, Result<MonthViewResponse>>
{
    public async Task<Result<MonthViewResponse>> Handle(GetMonthQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<MonthViewResponse>(access);

        var reference = new DateOnly(query.Year, query.Month, 1);
        var month = await monthRepository.FindByReferenceAsync(query.WorkspaceId, reference, ct);

        if (month is null)
        {
            var previousOpened = await monthRepository.ExistsAsync(query.WorkspaceId, reference.AddMonths(-1), ct);
            return Result.Success(new MonthViewResponse(query.Year, query.Month, Opened: false, previousOpened, Detail: null));
        }

        var detail = MonthDetailResponse.From(month, BusinessCalendar.Today(timeProvider));
        return Result.Success(new MonthViewResponse(query.Year, query.Month, Opened: true, PreviousOpened: true, detail));
    }
}
