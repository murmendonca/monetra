using MediatR;
using Monetra.Application.Import;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Import;

public class ImportSpreadsheetCommandHandler(
    IWorkspaceAccessService accessService,
    IMonthRepository monthRepository,
    IGroupRepository groupRepository,
    ICurrentUserService currentUser,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider)
    : IRequestHandler<ImportSpreadsheetCommand, Result<SpreadsheetImportResponse>>
{
    public async Task<Result<SpreadsheetImportResponse>> Handle(ImportSpreadsheetCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<SpreadsheetImportResponse>(access);

        if (SpreadsheetFile.TryRead(command.File) is not { } parsed)
            return Result.Failure<SpreadsheetImportResponse>(SpreadsheetFile.InvalidMessage);

        var existing = await monthRepository.ListReferencesAsync(command.WorkspaceId, ct);
        var today = BusinessCalendar.Today(timeProvider);
        var results = new List<SpreadsheetMonthResult>();
        var toImport = new List<(ParsedMonth Parsed, bool Replace)>();

        foreach (var parsedMonth in parsed.Months)
        {
            var status = SpreadsheetImportStatus.For(parsedMonth, existing);
            var skipReason = command.OnlyUntilCurrentMonth && SpreadsheetImportStatus.IsFuture(parsedMonth, today) ? "mês futuro" : status switch
            {
                SpreadsheetImportStatus.Empty => "aba sem lançamentos",
                SpreadsheetImportStatus.Closed => "mês fechado no Monetra",
                SpreadsheetImportStatus.Exists when !command.Replace => "mês já existe no Monetra",
                _ => null
            };

            if (skipReason is null)
                toImport.Add((parsedMonth, status == SpreadsheetImportStatus.Exists));
            else
                results.Add(new SpreadsheetMonthResult(parsedMonth.Year, parsedMonth.Month, "skipped", skipReason, 0));
        }

        var groups = await GroupsForAsync(command.WorkspaceId, toImport.SelectMany(m => m.Parsed.Entries).Select(e => e.Group), ct);

        foreach (var (parsedMonth, replace) in toImport)
        {
            if (replace)
            {
                // Remove e grava antes de criar o novo: o mês é único por espaço e referência.
                var old = await monthRepository.FindByReferenceAsync(command.WorkspaceId, new DateOnly(parsedMonth.Year, parsedMonth.Month, 1), ct);
                if (old is not null)
                {
                    monthRepository.Remove(old);
                    await unitOfWork.CommitAsync(ct);
                }
            }

            var month = SpreadsheetMonthBuilder.Build(parsedMonth, command.WorkspaceId, target => groups[target], currentUser.UserId);
            await monthRepository.AddAsync(month, ct);
            await unitOfWork.CommitAsync(ct);

            results.Add(new SpreadsheetMonthResult(parsedMonth.Year, parsedMonth.Month, replace ? "replaced" : "imported", null, parsedMonth.Entries.Count));
        }

        results = results.OrderBy(r => r.Year).ThenBy(r => r.Month).ToList();
        return Result.Success(new SpreadsheetImportResponse(
            results.Count(r => r.Status == "imported"),
            results.Count(r => r.Status == "replaced"),
            results.Count(r => r.Status == "skipped"),
            results));
    }

    /// <summary>
    /// Grupo do espaço para cada bloco da planilha, pelo nome. Se o grupo foi excluído ou renomeado, é criado de novo no fim da lista.
    /// </summary>
    private async Task<Dictionary<TargetGroup, Group>> GroupsForAsync(int workspaceId, IEnumerable<TargetGroup> targets, CancellationToken ct)
    {
        var groups = (await groupRepository.ListTrackedByWorkspaceAsync(workspaceId, ct)).ToList();
        var map = new Dictionary<TargetGroup, Group>();

        foreach (var target in targets.Distinct())
        {
            var name = TargetGroupNames.For(target);
            // Com dois grupos de mesmo nome, prefere o ativo; um desativado recebe o histórico e continua desativado.
            var group = groups.Where(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)).OrderByDescending(g => g.Active).FirstOrDefault();
            if (group is null)
            {
                var kind = target == TargetGroup.Income ? EntryKind.Income : EntryKind.Expense;
                group = new Group(workspaceId, name, kind, groups.Count == 0 ? 0 : groups.Max(g => g.SortOrder) + 1);
                await groupRepository.AddAsync(group, ct);
                groups.Add(group);
            }

            map[target] = group;
        }

        return map;
    }
}
