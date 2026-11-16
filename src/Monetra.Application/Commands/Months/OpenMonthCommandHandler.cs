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

namespace Monetra.Application.Commands.Months;

public class OpenMonthCommandHandler(
    IWorkspaceAccessService accessService,
    IMonthRepository monthRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<OpenMonthCommand, Result<MonthDetailResponse>>
{
    public async Task<Result<MonthDetailResponse>> Handle(OpenMonthCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<MonthDetailResponse>(access);

        var month = new Month(command.WorkspaceId, command.Year, command.Month);

        if (await monthRepository.ExistsAsync(command.WorkspaceId, month.Reference, ct))
            return Result.Failure<MonthDetailResponse>("Este mês já foi aberto.");

        if (command.CopyFromPrevious)
        {
            var previous = await monthRepository.FindByReferenceAsync(command.WorkspaceId, month.PreviousReference, ct);
            if (previous is null)
                return Result.Failure<MonthDetailResponse>("O mês anterior ainda não foi aberto.");

            month.CopyEntriesFrom(previous, currentUser.UserId);
        }

        // Recorrências e parcelas entram sempre, com ou sem cópia do mês anterior.
        await entryGenerator.ApplyTemplatesAsync(month, currentUser.UserId, ct);

        await monthRepository.AddAsync(month, ct);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(MonthDetailResponse.From(month, BusinessCalendar.Today(timeProvider)));
    }
}
