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
    ICategoryRepository categoryRepository,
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

        var (categoryFound, category) = await CategoryLookup.FindAsync(categoryRepository, command.WorkspaceId, command.CategoryId, ct);
        if (!categoryFound)
            return Result.Failure<InstallmentPlanResponse>(CategoryLookup.NotFound);

        var plan = await planRepository.FindAsync(command.WorkspaceId, command.PlanId, ct);
        if (plan is null)
            return Result.NotFound<InstallmentPlanResponse>("Parcelamento não encontrado.");

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<InstallmentPlanResponse>("Grupo não encontrado.");

        plan.Update(group, command.Description, command.InstallmentAmount, command.DueDay, command.Notes);
        plan.SetCategory(category);

        var today = BusinessCalendar.Today(timeProvider);
        var currentMonth = MonthMath.FirstDay(today.Year, today.Month);
        var from = command is { FromYear: int year, FromMonth: int month } ? MonthMath.FirstDay(year, month) : currentMonth;

        // O total muda antes dos valores: a lista de valores vem com o total novo.
        var totalChanged = command.TotalInstallments is int total && total != plan.TotalInstallments;
        if (totalChanged)
            plan.ChangeTotal(command.TotalInstallments!.Value, await entryRepository.HighestPaidInstallmentAsync(plan.Id, ct));

        if (command.InstallmentAmounts is not null)
            plan.SetAmounts(command.InstallmentAmounts);
        else if (plan.HasVariableAmounts && command.FromYear is not null)
            plan.SetAmountFrom(plan.InstallmentNumberFor(from) ?? plan.FirstInstallmentNumber, command.InstallmentAmount);

        if (totalChanged)
            foreach (var entry in await entryGenerator.FitToPlanEndAsync(plan, currentUser.UserId, ct))
                entryRepository.Remove(entry);

        if (command.ApplyToPendingEntries)
        {
            foreach (var entry in await entryGenerator.PendingEntriesAsync(plan, from, ct))
            {
                entry.Update(group, plan.Description, plan.AmountFor(entry.InstallmentNumber ?? 0), plan.DueDay, plan.Notes, currentUser.UserId);
                entry.SetCategory(category, currentUser.UserId);
            }
        }

        await unitOfWork.CommitAsync(ct);

        var paid = await entryRepository.CountPaidInstallmentsAsync(plan.Id, ct);
        return Result.Success(InstallmentPlanResponse.From(plan, paid, currentMonth));
    }
}
