using MediatR;
using Monetra.Application.Import;
using Monetra.Application.Responses;
using Monetra.Application.Services;
using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;
using Monetra.Domain.Shared;

namespace Monetra.Application.Commands.Import;

public class PreviewSpreadsheetImportCommandHandler(
    IWorkspaceAccessService accessService,
    IMonthRepository monthRepository,
    IGroupRepository groupRepository,
    TimeProvider timeProvider)
    : IRequestHandler<PreviewSpreadsheetImportCommand, Result<SpreadsheetImportPreviewResponse>>
{
    public async Task<Result<SpreadsheetImportPreviewResponse>> Handle(PreviewSpreadsheetImportCommand command, CancellationToken ct)
    {
        var access = await accessService.EnsureRoleAsync(command.WorkspaceId, WorkspaceRole.Editor, ct);
        if (access.IsFailure)
            return Result.Failure<SpreadsheetImportPreviewResponse>(access);

        if (SpreadsheetFile.TryRead(command.File) is not { } parsed)
            return Result.Failure<SpreadsheetImportPreviewResponse>(SpreadsheetFile.InvalidMessage);

        var existing = await monthRepository.ListReferencesAsync(command.WorkspaceId, ct);
        var today = BusinessCalendar.Today(timeProvider);

        var months = parsed.Months
            .Select(m => new SpreadsheetMonthPreview(
                m.Year, m.Month, m.SheetName, m.Entries.Count,
                SpreadsheetMonthBuilder.Income(m), SpreadsheetMonthBuilder.Expense(m),
                m.SheetIncome, m.SheetExpense,
                SpreadsheetImportStatus.For(m, existing),
                SpreadsheetImportStatus.IsFuture(m, today),
                m.Warnings))
            .ToList();

        var targetNames = parsed.Months.SelectMany(m => m.Entries).Select(e => TargetGroupNames.For(e.Group)).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var groups = await groupRepository.ListByWorkspaceAsync(command.WorkspaceId, ct);
        var activeNames = groups.Where(g => g.Active).Select(g => g.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var inactiveGroups = groups
            .Where(g => !g.Active && targetNames.Contains(g.Name) && !activeNames.Contains(g.Name))
            .Select(g => g.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        return Result.Success(new SpreadsheetImportPreviewResponse(
            months,
            parsed.Skipped.Select(s => new SpreadsheetSkippedSheet(s.SheetName, s.Reason)).ToList(),
            inactiveGroups));
    }
}
