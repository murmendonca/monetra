using MediatR;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Purchases;

public class UpdateCardPurchaseCommandHandler(
    IWorkspaceAccessService accessService,
    ICategoryRepository categoryRepository,
    IEntryRepository entryRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateCardPurchaseCommand, Result<EntryResponse>>
{
    public async Task<Result<EntryResponse>> Handle(UpdateCardPurchaseCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<EntryResponse>(access);

        var (categoryFound, category) = await CategoryLookup.FindAsync(categoryRepository, command.WorkspaceId, command.CategoryId, ct);
        if (!categoryFound)
            return Result.Failure<EntryResponse>(CategoryLookup.NotFound);

        var bill = await entryRepository.FindAsync(command.WorkspaceId, command.EntryId, ct);
        var purchase = bill?.Purchases.FirstOrDefault(p => p.Id == command.PurchaseId);
        if (bill is null || purchase is null)
            return Result.NotFound<EntryResponse>("Compra não encontrada.");

        bill.UpdatePurchase(purchase, command.Description, command.Amount, command.PurchaseDate, currentUser.UserId);
        bill.SetPurchaseCategory(purchase, category, currentUser.UserId);
        await unitOfWork.CommitAsync(ct);

        return Result.Success(EntryResponse.From(bill, BusinessCalendar.Today(timeProvider)));
    }
}
