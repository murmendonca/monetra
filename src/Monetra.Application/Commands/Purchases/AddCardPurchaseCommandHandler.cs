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

namespace Monetra.Application.Commands.Purchases;

public class AddCardPurchaseCommandHandler(
    IWorkspaceAccessService accessService,
    ICategoryRepository categoryRepository,
    IEntryRepository entryRepository,
    ICardRepository cardRepository,
    IInstallmentPlanRepository planRepository,
    IMonthEntryGenerator entryGenerator,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<AddCardPurchaseCommand, Result<EntryResponse>>
{
    public async Task<Result<EntryResponse>> Handle(AddCardPurchaseCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<EntryResponse>(access);

        var (categoryFound, category) = await CategoryLookup.FindAsync(categoryRepository, command.WorkspaceId, command.CategoryId, ct);
        if (!categoryFound)
            return Result.Failure<EntryResponse>(CategoryLookup.NotFound);

        var bill = await entryRepository.FindAsync(command.WorkspaceId, command.EntryId, ct);
        if (bill is null)
            return Result.NotFound<EntryResponse>("Fatura não encontrada.");

        if (bill.CardId is not int cardId)
            return Result.Failure<EntryResponse>("Compras só podem ser lançadas em faturas de cartão.");

        if (command.ReplacesEntryId is int replacedId)
        {
            var replaced = await entryRepository.FindAsync(command.WorkspaceId, replacedId, ct);
            if (replaced is null)
                return Result.NotFound<EntryResponse>("O lançamento a substituir não foi encontrado.");
            if (replaced.MonthId != bill.MonthId)
                return Result.Failure<EntryResponse>("O lançamento a substituir é de outro mês.");
            if (replaced.IsGenerated || replaced.IsPaid)
                return Result.Failure<EntryResponse>("Só um lançamento avulso e em aberto pode virar compra no cartão.");

            replaced.Month!.EnsureOpen();
            entryRepository.Remove(replaced);
        }

        if (command.Installments == 1)
        {
            var purchase = bill.AddPurchase(command.Description, command.Amount, command.PurchaseDate, currentUser.UserId);
            bill.SetPurchaseCategory(purchase, category, currentUser.UserId);
        }
        else
        {
            bill.Month!.EnsureOpen();
            var card = await cardRepository.FindAsync(command.WorkspaceId, cardId, ct)
                       ?? throw new InvalidOperationException("Cartão da fatura não encontrado.");

            var plan = InstallmentPlan.ForCard(card, command.Description, command.Amount, command.Installments,
                bill.Month.Reference, currentUser.UserId, command.CurrentInstallment);
            // As parcelas (desta e das próximas faturas) nascem com a categoria do parcelamento.
            plan.SetCategory(category);

            await planRepository.AddAsync(plan, ct);
            // Lança a parcela atual nesta fatura e as demais nos meses seguintes que já estiverem abertos.
            await entryGenerator.ApplyToOpenMonthsAsync(plan, currentUser.UserId, ct);
        }

        await unitOfWork.CommitAsync(ct);
        return Result.Success(EntryResponse.From(bill, BusinessCalendar.Today(timeProvider)));
    }
}
