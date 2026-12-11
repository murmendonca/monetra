using Microsoft.EntityFrameworkCore;
using Monetra.Application.Import;
using Monetra.Domain.Entities;
using Monetra.Domain.Enums;
using Monetra.Infra.Context;

namespace Monetra.Importer;

public record MonthImportResult(ParsedMonth Parsed, string Status, int Entries, decimal Income, decimal Expense);

/// <summary>Grava os meses lidos num espaço do usuário. Mês já existente é pulado (ou substituído com --replace).</summary>
public class DatabaseImporter(AppDbContext db)
{
    public async Task<(Workspace Workspace, bool Created)> EnsureWorkspaceAsync(Guid userId, string name, CancellationToken ct)
    {
        var workspace = await (
                from w in db.Workspaces
                join m in db.WorkspaceMembers on w.Id equals m.WorkspaceId
                where m.UserId == userId && m.Role == WorkspaceRole.Owner && w.Name == name
                select w)
            .FirstOrDefaultAsync(ct);

        if (workspace is not null)
            return (workspace, false);

        workspace = new Workspace(name, userId);
        db.Workspaces.Add(workspace);
        await db.SaveChangesAsync(ct);
        return (workspace, true);
    }

    public async Task<MonthImportResult> ImportMonthAsync(Workspace workspace, Guid userId, ParsedMonth parsed, bool replace, CancellationToken ct)
    {
        var reference = new DateOnly(parsed.Year, parsed.Month, 1);
        var existing = await db.Months.FirstOrDefaultAsync(m => m.WorkspaceId == workspace.Id && m.Reference == reference, ct);

        if (existing is not null && !replace)
            return new MonthImportResult(parsed, "já existia (pulado)", 0, 0, 0);

        if (existing is not null)
        {
            db.Months.Remove(existing);
            await db.SaveChangesAsync(ct);
        }

        var groups = await db.Groups.Where(g => g.WorkspaceId == workspace.Id).ToListAsync(ct);
        var month = SpreadsheetMonthBuilder.Build(parsed, workspace.Id, target =>
        {
            var name = TargetGroupNames.For(target);
            var group = groups.FirstOrDefault(g => g.Name == name);
            if (group is null)
            {
                group = new Group(workspace.Id, name, target == TargetGroup.Income ? EntryKind.Income : EntryKind.Expense,
                    groups.Count == 0 ? 0 : groups.Max(g => g.SortOrder) + 10);
                groups.Add(group);
                db.Groups.Add(group);
            }

            return group;
        }, userId);

        db.Months.Add(month);
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();

        return new MonthImportResult(parsed, existing is null ? "importado" : "substituído", parsed.Entries.Count,
            SpreadsheetMonthBuilder.Income(parsed), SpreadsheetMonthBuilder.Expense(parsed));
    }
}
