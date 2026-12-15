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

namespace Monetra.Application.Commands.Installments;

public class CreateInstallmentPlanCommandHandler(
    IWorkspaceAccessService accessService,
    ICategoryRepository categoryRepository,
    IGroupRepository groupRepository,
    IInstallmentPlanRepository planRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<CreateInstallmentPlanCommand, Result<InstallmentPlanResponse>>
{
    public async Task<Result<InstallmentPlanResponse>> Handle(CreateInstallmentPlanCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<InstallmentPlanResponse>(access);

        var (categoryFound, category) = await CategoryLookup.FindAsync(categoryRepository, command.WorkspaceId, command.CategoryId, ct);
        if (!categoryFound)
            return Result.Failure<InstallmentPlanResponse>(CategoryLookup.NotFound);

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<InstallmentPlanResponse>("Grupo não encontrado.");

        var plan = new InstallmentPlan(group, command.Description, command.InstallmentAmount, command.TotalInstallments,
            command.FirstInstallmentNumber, MonthMath.FirstDay(command.FirstYear, command.FirstMonth),
            command.DueDay, command.Notes, currentUser.UserId);
        plan.SetCategory(category);
        plan.SetAmounts(command.InstallmentAmounts);

        await planRepository.AddAsync(plan, ct);
        await entryGenerator.ApplyToOpenMonthsAsync(plan, currentUser.UserId, ct);
        await unitOfWork.CommitAsync(ct);

        var today = BusinessCalendar.Today(timeProvider);
        return Result.Success(InstallmentPlanResponse.From(plan, paidInApp: 0, MonthMath.FirstDay(today.Year, today.Month)));
    }
}
