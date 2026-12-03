using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Cards;

public class UpdateCardCommandHandler(
    IWorkspaceAccessService accessService,
    IGroupRepository groupRepository,
    ICardRepository cardRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateCardCommand, Result<CardResponse>>
{
    public async Task<Result<CardResponse>> Handle(UpdateCardCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<CardResponse>(access);

        var card = await cardRepository.FindAsync(command.WorkspaceId, command.CardId, ct);
        if (card is null)
            return Result.NotFound<CardResponse>("Cartão não encontrado.");

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<CardResponse>("Grupo não encontrado.");

        card.Update(group, command.Name, command.Holder, command.DueDay, command.IsThirdParty);
        card.SetClosingDay(command.ClosingDay);

        var today = BusinessCalendar.Today(timeProvider);
        foreach (var bill in await entryGenerator.PendingBillsAsync(card, MonthMath.FirstDay(today.Year, today.Month), ct))
            bill.Update(group, card.Name, bill.HasPurchases ? bill.DeclaredAmount ?? 0m : bill.Amount, card.DueDay, bill.Notes, currentUser.UserId);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(CardResponse.From(card));
    }
}
