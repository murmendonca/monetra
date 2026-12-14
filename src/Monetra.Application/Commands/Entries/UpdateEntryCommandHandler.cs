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
using Group = Monetra.Domain.Entities.Group;

namespace Monetra.Application.Commands.Entries;

public partial class UpdateEntryCommandHandler(
    IWorkspaceAccessService accessService,
    ICategoryRepository categoryRepository,
    IEntryRepository entryRepository,
    IGroupRepository groupRepository,
    IInstallmentPlanRepository planRepository,
    IMonthRepository monthRepository,
    IRecurrenceRepository recurrenceRepository,
    IMonthEntryGenerator entryGenerator,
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

        if (command.MakeRecurring && entry.IsGenerated)
            return Result.Failure<EntryResponse>("Só lançamentos avulsos podem virar fixo.");

        // As cópias são achadas pelo nome e grupo de antes da edição (a edição pode renomear o lançamento).
        var (previousGroupId, previousDescription, previousCategoryId) = (entry.GroupId, entry.Description, entry.CategoryId);

        entry.Update(group, command.Description, command.Amount, command.DueDay, command.Notes, currentUser.UserId);
        entry.SetCategory(category, currentUser.UserId);

        // Mudar o grupo ou a categoria vale deste mês em diante: os meses abertos seguintes acompanham. Virar fixo ou
        // parcelamento já leva grupo e categoria ao que cria.
        var converting = command.MakeRecurring || command.TotalInstallments is not null;
        var groupChanged = previousGroupId != group.Id;
        var categoryChanged = previousCategoryId != entry.CategoryId;
        if ((groupChanged && !command.MakeRecurring) || (categoryChanged && !converting))
            await ApplyToFollowingAsync(entry, groupChanged && !command.MakeRecurring ? group : null,
                categoryChanged && !converting, category, previousGroupId, previousDescription, ct);

        if (command.ApplyAmountToFollowing && !entry.IsGenerated && command.TotalInstallments is null && !command.MakeRecurring)
            await ApplyAmountToFollowingAsync(entry, previousGroupId, previousDescription, command.Amount, ct);

        if (command is { CurrentInstallment: int current, TotalInstallments: int total })
            await ConvertToInstallmentsAsync(entry, previousDescription, current, total, category, ct);
        else if (command.MakeRecurring)
            await ConvertToRecurrenceAsync(entry, previousGroupId, previousDescription, command.RecurringMonths, category, ct);

        await unitOfWork.CommitAsync(ct);

        return Result.Success(EntryResponse.From(entry, BusinessCalendar.Today(timeProvider)));
    }

    /// <summary>
    /// Leva a troca de grupo e/ou de categoria aos meses abertos seguintes: o fixo ou parcelamento muda inteiro (e os
    /// lançamentos dele nesses meses também); num avulso, os lançamentos com o nome e grupo de antes (cópias avulsas, ou o fixo
    /// ou parcelamento em que ele virou depois). Pagos também mudam: grupo e
    /// categoria só organizam, não mexem em valores. Fatura de cartão segue o cartão e fica de fora.
    /// </summary>
    private async Task ApplyToFollowingAsync(Entry entry, Group? group, bool applyCategory, Category? category,
        int previousGroupId, string previousDescription, CancellationToken ct)
    {
        if (entry.IsCardBill)
            return;

        var userId = currentUser.UserId;
        var following = await monthRepository.ListOpenFromAsync(entry.WorkspaceId, entry.Month!.Reference.AddMonths(1), ct);
        var entries = following.SelectMany(m => m.Entries);

        if (entry.RecurrenceId is int recurrenceId)
        {
            if (await recurrenceRepository.FindAsync(entry.WorkspaceId, recurrenceId, ct) is { } recurrence)
            {
                if (group is not null) recurrence.MoveToGroup(group);
                if (applyCategory) recurrence.SetCategory(category);
            }
            entries = entries.Where(e => e.RecurrenceId == recurrenceId);
        }
        else if (entry.InstallmentPlanId is int planId)
        {
            if (await planRepository.FindAsync(entry.WorkspaceId, planId, ct) is { } plan)
            {
                if (group is not null) plan.MoveToGroup(group);
                if (applyCategory) plan.SetCategory(category);
            }
            entries = entries.Where(e => e.InstallmentPlanId == planId);
        }
        else
        {
            // Cópias avulsas de mesmo nome e grupo; e, se nos meses seguintes ele virou fixo ou parcelamento (ex.: fixo criado
            // a partir de janeiro), esse fixo ou parcelamento também acompanha.
            entries = entries.Where(e => !e.IsCardBill && e.GroupId == previousGroupId &&
                string.Equals(e.Description.Trim(), previousDescription.Trim(), StringComparison.OrdinalIgnoreCase)).ToList();

            foreach (var id in entries.Select(e => e.RecurrenceId).OfType<int>().Distinct())
                if (await recurrenceRepository.FindAsync(entry.WorkspaceId, id, ct) is { } recurrence)
                {
                    if (group is not null) recurrence.MoveToGroup(group);
                    if (applyCategory) recurrence.SetCategory(category);
                }

            foreach (var id in entries.Select(e => e.InstallmentPlanId).OfType<int>().Distinct())
                if (await planRepository.FindAsync(entry.WorkspaceId, id, ct) is { } plan)
                {
                    if (group is not null) plan.MoveToGroup(group);
                    if (applyCategory) plan.SetCategory(category);
                }
        }

        foreach (var e in entries.ToList())
        {
            if (group is not null) e.MoveToGroup(group);
            if (applyCategory) e.SetCategory(category, userId);
        }
    }

    /// <summary>Muda só o valor das cópias avulsas nos meses abertos seguintes; o resto de cada uma fica como está.</summary>
    private async Task ApplyAmountToFollowingAsync(Entry entry, int groupId, string description, decimal amount, CancellationToken ct)
    {
        var reference = entry.Month!.Reference;
        var months = await monthRepository.ListOpenFromAsync(entry.WorkspaceId, reference.AddMonths(1), ct);
        foreach (var copy in FollowingCopies.Find(months, reference, groupId, description, entry.Id).ToList())
            copy.Update(copy.Group!, copy.Description, amount, copy.DueDay, copy.Notes, currentUser.UserId);
    }

    /// <summary>
    /// O lançamento vira o primeiro mês de um fixo novo. Nos meses abertos seguintes dentro do período do fixo, uma cópia
    /// avulsa com o nome e grupo de antes (ex.: veio da planilha) passa a fazer parte dele, com o nome, grupo e dia novos e o
    /// valor que já tinha; nos outros meses o fixo é lançado.
    /// </summary>
    private async Task ConvertToRecurrenceAsync(Entry entry, int groupId, string description, int? months, Category? category,
        CancellationToken ct)
    {
        var userId = currentUser.UserId;
        var recurrence = entry.ConvertToRecurrence(userId);
        recurrence.SetCategory(category);
        if (months is int count)
            recurrence.EndAfter(recurrence.StartMonth.AddMonths(count - 1));
        await recurrenceRepository.AddAsync(recurrence, ct);

        var following = await monthRepository.ListOpenFromAsync(entry.WorkspaceId, recurrence.StartMonth.AddMonths(1), ct);
        foreach (var month in following.Where(m => recurrence.AppliesTo(m.Reference)))
        {
            var copy = month.Entries.FirstOrDefault(e =>
                !e.IsGenerated && e.GroupId == groupId &&
                string.Equals(e.Description.Trim(), description.Trim(), StringComparison.OrdinalIgnoreCase));
            if (copy is null)
                continue;

            copy.Update(entry.Group!, entry.Description, copy.Amount, entry.DueDay, copy.Notes, userId);
            copy.SetCategory(category, userId);
            copy.LinkToRecurrence(recurrence, userId);
        }

        await entryGenerator.ApplyToOpenMonthsAsync(recurrence, userId, ct);
    }

    /// <summary>
    /// O lançamento vira a parcela atual de um parcelamento novo. Nos meses abertos seguintes, um lançamento avulso
    /// com o nome de antes ou o novo (ex.: veio da planilha e foi renomeado agora) vira a parcela daquele mês, com o nome
    /// e o valor do parcelamento (se ainda não foi pago); nos outros, a parcela é lançada. O grupo das cópias já
    /// acompanhou a troca de grupo antes desta conversão.
    /// </summary>
    private async Task ConvertToInstallmentsAsync(Entry entry, string previousDescription, int current, int total, Category? category,
        CancellationToken ct)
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
                (string.Equals(e.Description.Trim(), entry.Description, StringComparison.OrdinalIgnoreCase) ||
                 string.Equals(e.Description.Trim(), previousDescription.Trim(), StringComparison.OrdinalIgnoreCase)));

            if (existing is not null)
            {
                // "parcela 7/10" anotada (da planilha) sai da observação: o número passa a aparecer sozinho.
                var notes = existing.Notes is { } noted && NotedInstallment().IsMatch(noted)
                    ? NotedInstallment().Replace(noted, "").Trim(' ', ';', ',', '-', '·')
                    : existing.Notes;
                existing.Update(entry.Group!, entry.Description, existing.IsPaid ? existing.Amount : plan.InstallmentAmount,
                    existing.DueDay, string.IsNullOrEmpty(notes) ? null : notes, userId);
                existing.LinkToInstallment(plan, number, userId);
            }
            else
                month.ApplyInstallment(plan, userId);
        }
    }

    [GeneratedRegex(@"parcela\s*\d{1,3}\s*/{1,2}\s*\d{1,3}", RegexOptions.IgnoreCase)]
    private static partial Regex NotedInstallment();
}
