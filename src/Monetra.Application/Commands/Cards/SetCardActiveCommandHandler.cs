using MediatR;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Cards;

public class SetCardActiveCommandHandler(
    IWorkspaceAccessService accessService,
    ICardRepository cardRepository,
    IEntryRepository entryRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<SetCardActiveCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(SetCardActiveCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<bool>(access);

        var card = await cardRepository.FindAsync(command.WorkspaceId, command.CardId, ct);
        if (card is null)
            return Result.NotFound<bool>("Cartão não encontrado.");

        var today = BusinessCalendar.Today(timeProvider);
        var currentMonth = MonthMath.FirstDay(today.Year, today.Month);

        card.SetActive(command.Active);

        if (command.Active)
        {
            await entryGenerator.ApplyToOpenMonthsAsync(card, currentMonth, currentUser.UserId, ct);
        }
        else
        {
            foreach (var bill in await entryGenerator.PendingBillsAsync(card, currentMonth, ct))
                if (bill.Amount == 0 && !bill.HasPurchases)
                    entryRepository.Remove(bill);
        }

        await unitOfWork.CommitAsync(ct);
        return Result.Success(true);
    }
}
