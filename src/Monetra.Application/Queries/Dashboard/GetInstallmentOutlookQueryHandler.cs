using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Queries.Dashboard;

public class GetInstallmentOutlookQueryHandler(
    IWorkspaceAccessService accessService,
    IInstallmentPlanRepository planRepository,
    IEntryRepository entryRepository,
    TimeProvider timeProvider)
    : IRequestHandler<GetInstallmentOutlookQuery, Result<InstallmentOutlookResponse>>
{
    public async Task<Result<InstallmentOutlookResponse>> Handle(GetInstallmentOutlookQuery query, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(query.WorkspaceId, WorkspaceRole.Viewer, ct);
        if (access.IsFailure)
            return Result.Failure<InstallmentOutlookResponse>(access);

        var today = BusinessCalendar.Today(timeProvider);
        var currentMonth = MonthMath.FirstDay(today.Year, today.Month);

        var plans = (await planRepository.ListWithProgressAsync(query.WorkspaceId, ct))
            .Select(p => InstallmentPlanResponse.From(p.Plan, p.PaidInstallments, currentMonth));
        var noteFacts = await entryRepository.ListInstallmentNotesAsync(query.WorkspaceId, ct);

        return Result.Success(InstallmentOutlookResponse.Build(currentMonth, plans, noteFacts));
    }
}
