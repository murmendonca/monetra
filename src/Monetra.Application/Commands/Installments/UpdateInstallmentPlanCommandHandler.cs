using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Installments;

public class UpdateInstallmentPlanCommandHandler(
    IWorkspaceAccessService accessService,
    IGroupRepository groupRepository,
    IInstallmentPlanRepository planRepository,
    IEntryRepository entryRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateInstallmentPlanCommand, Result<InstallmentPlanResponse>>
{
    public async Task<Result<InstallmentPlanResponse>> Handle(UpdateInstallmentPlanCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<InstallmentPlanResponse>(access);

        var plan = await planRepository.FindAsync(command.WorkspaceId, command.PlanId, ct);
        if (plan is null)
            return Result.NotFound<InstallmentPlanResponse>("Parcelamento não encontrado.");

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<InstallmentPlanResponse>("Grupo não encontrado.");

        plan.Update(group, command.Description, command.InstallmentAmount, command.DueDay, command.Notes);

        var today = BusinessCalendar.Today(timeProvider);
        var currentMonth = MonthMath.FirstDay(today.Year, today.Month);

        if (command.ApplyToPendingEntries)
        {
            foreach (var entry in await entryGenerator.PendingEntriesAsync(plan, currentMonth, ct))
                entry.Update(group, plan.Description, plan.InstallmentAmount, plan.DueDay, plan.Notes, currentUser.UserId);
        }

        await unitOfWork.CommitAsync(ct);

        var paid = await entryRepository.CountPaidInstallmentsAsync(plan.Id, ct);
        return Result.Success(InstallmentPlanResponse.From(plan, paid, currentMonth));
    }
}
