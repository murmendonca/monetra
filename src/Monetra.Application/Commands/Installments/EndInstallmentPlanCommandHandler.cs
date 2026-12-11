using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Installments;

public class EndInstallmentPlanCommandHandler(
    IWorkspaceAccessService accessService,
    IInstallmentPlanRepository planRepository,
    IEntryRepository entryRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork)
    : IRequestHandler<EndInstallmentPlanCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(EndInstallmentPlanCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var plan = await planRepository.FindAsync(command.WorkspaceId, command.PlanId, ct);
        if (plan is null)
            return Result.NotFound<bool>("Parcelamento não encontrado.");

        var lastMonth = MonthMath.FirstDay(command.LastYear, command.LastMonth);
        plan.EndAfter(lastMonth);

        foreach (var entry in await entryGenerator.FitToPlanEndAsync(plan, currentUser.UserId, ct))
            entryRepository.Remove(entry);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
