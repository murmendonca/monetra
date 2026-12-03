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

namespace Monetra.Application.Commands.Cards;

public class CreateCardCommandHandler(
    IWorkspaceAccessService accessService,
    IGroupRepository groupRepository,
    ICardRepository cardRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<CreateCardCommand, Result<CardResponse>>
{
    public async Task<Result<CardResponse>> Handle(CreateCardCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<CardResponse>(access);

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<CardResponse>("Grupo não encontrado.");

        var card = new Card(group, command.Name, command.Holder, command.DueDay, command.IsThirdParty);
        card.SetClosingDay(command.ClosingDay);
        await cardRepository.AddAsync(card, ct);

        var today = BusinessCalendar.Today(timeProvider);
        await entryGenerator.ApplyToOpenMonthsAsync(card, MonthMath.FirstDay(today.Year, today.Month), currentUser.UserId, ct);

        await unitOfWork.CommitAsync(ct);
        return Result.Success(CardResponse.From(card));
    }
}
