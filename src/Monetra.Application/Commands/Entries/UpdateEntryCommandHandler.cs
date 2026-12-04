using System.Text.RegularExpressions;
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

namespace Monetra.Application.Commands.Entries;

public partial class UpdateEntryCommandHandler(
    IWorkspaceAccessService accessService,
    ICategoryRepository categoryRepository,
    IEntryRepository entryRepository,
    IGroupRepository groupRepository,
    IInstallmentPlanRepository planRepository,
    IMonthRepository monthRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<UpdateEntryCommand, Result<EntryResponse>>
{
    public async Task<Result<EntryResponse>> Handle(UpdateEntryCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<EntryResponse>(access);

        var (categoryFound, category) = await CategoryLookup.FindAsync(categoryRepository, command.WorkspaceId, command.CategoryId, ct);
        if (!categoryFound)
            return Result.Failure<EntryResponse>(CategoryLookup.NotFound);

        var entry = await entryRepository.FindAsync(command.WorkspaceId, command.EntryId, ct);
        if (entry is null)
            return Result.NotFound<EntryResponse>("Lançamento não encontrado.");

        var group = await groupRepository.FindAsync(command.WorkspaceId, command.GroupId, ct);
        if (group is null)
            return Result.Failure<EntryResponse>("Grupo não encontrado.");

        if (command is { CurrentInstallment: not null, TotalInstallments: not null } && entry.IsGenerated)
            return Result.Failure<EntryResponse>("Só lançamentos avulsos podem virar parcelamento.");

        entry.Update(group, command.Description, command.Amount, command.DueDay, command.Notes, currentUser.UserId);
        entry.SetCategory(category, currentUser.UserId);

        if (command is { CurrentInstallment: int current, TotalInstallments: int total })
            await ConvertToInstallmentsAsync(entry, current, total, category, ct);

        await unitOfWork.CommitAsync(ct);

        return Result.Success(EntryResponse.From(entry, BusinessCalendar.Today(timeProvider)));
    }

    /// <summary>
    /// O lançamento vira a parcela atual de um parcelamento novo. Nos meses abertos seguintes, um lançamento avulso
    /// com o mesmo nome e grupo (ex.: veio da planilha) vira a parcela daquele mês; nos outros, a parcela é lançada.
    /// </summary>
    private async Task ConvertToInstallmentsAsync(Entry entry, int current, int total, Category? category, CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var plan = entry.ConvertToInstallments(current, total, userId);
        plan.SetCategory(category);
        await planRepository.AddAsync(plan, ct);

        var following = await monthRepository.ListOpenFromAsync(entry.WorkspaceId, entry.Month!.Reference.AddMonths(1), ct);
        foreach (var month in following)
        {
            if (plan.InstallmentNumberFor(month.Reference) is not int number)
                continue;

            var existing = month.Entries.FirstOrDefault(e =>
                !e.IsGenerated && e.GroupId == entry.GroupId &&
                string.Equals(e.Description.Trim(), entry.Description, StringComparison.OrdinalIgnoreCase));

            if (existing is not null)
            {
                existing.LinkToInstallment(plan, number, userId);
                // "parcela 7/10" anotada (da planilha) sai da observação: o número passa a aparecer sozinho.
                if (existing.Notes is { } notes && NotedInstallment().IsMatch(notes))
                    existing.Update(existing.Group!, existing.Description, existing.Amount, existing.DueDay,
                        NotedInstallment().Replace(notes, "").Trim(' ', ';', ',', '-', '·'), userId);
            }
            else
                month.ApplyInstallment(plan, userId);
        }
    }

    [GeneratedRegex(@"parcela\s*\d{1,3}\s*/{1,2}\s*\d{1,3}", RegexOptions.IgnoreCase)]
    private static partial Regex NotedInstallment();
}
