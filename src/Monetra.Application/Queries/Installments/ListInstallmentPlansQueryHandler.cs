using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Queries.Installments;

public class ListInstallmentPlansQueryHandler(
    IWorkspaceAccessService accessService,
    IInstallmentPlanRepository planRepository,
    TimeProvider timeProvider)
    : IRequestHandler<ListInstallmentPlansQuery, Result<IReadOnlyList<InstallmentPlanResponse>>>
{
    public async Task<Result<IReadOnlyList<InstallmentPlanResponse>>> Handle(ListInstallmentPlansQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<IReadOnlyList<InstallmentPlanResponse>>(access);

        var today = BusinessCalendar.Today(timeProvider);
        var currentMonth = MonthMath.FirstDay(today.Year, today.Month);
        var plans = await planRepository.ListWithProgressAsync(query.WorkspaceId, ct);

        return Result.Success<IReadOnlyList<InstallmentPlanResponse>>(
            plans.Select(p => InstallmentPlanResponse.From(p.Plan, p.PaidInstallments, currentMonth)).ToList());
    }
}
