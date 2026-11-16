using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Commands.Months;

public class SetMonthClosedCommandHandler(
    IWorkspaceAccessService accessService,
    IMonthRepository monthRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<SetMonthClosedCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(SetMonthClosedCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var month = await monthRepository.FindAsync(command.WorkspaceId, command.MonthId, ct);
        if (month is null)
            return Result.NotFound<bool>("Mês não encontrado.");

        if (command.Closed)
            month.Close(timeProvider.GetUtcNow().UtcDateTime);
        else
            month.Reopen();

        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
