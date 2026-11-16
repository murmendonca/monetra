using Microsoft.EntityFrameworkCore;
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
        var month = new Month(workspace.Id, parsed.Year, parsed.Month);

        foreach (var item in parsed.Entries)
        {
            var groupName = TargetGroupNames.For(item.Group);
            var group = groups.FirstOrDefault(g => g.Name == groupName)
                        ?? throw new InvalidOperationException($"Grupo \"{groupName}\" não existe no espaço.");

            var entry = month.AddEntry(group, item.Description, item.Amount, item.DueDay, item.Notes, userId);
            if (item.Paid)
                entry.MarkPaid(item.DueDay is int day ? month.DueDateFor(day) : month.Reference, userId);
        }

        var notes = BuildNotes(parsed);
        if (notes is not null)
            month.UpdateNotes(notes);

        db.Months.Add(month);
        await db.SaveChangesAsync(ct);
        db.ChangeTracker.Clear();

        var income = parsed.Entries.Where(e => e.Group == TargetGroup.Income).Sum(e => e.Amount);
        var expense = parsed.Entries.Where(e => e.Group != TargetGroup.Income).Sum(e => e.Amount);
        return new MonthImportResult(parsed, existing is null ? "importado" : "substituído", parsed.Entries.Count, income, expense);
    }

    private static string? BuildNotes(ParsedMonth parsed)
    {
        if (parsed.Notes.Count == 0)
            return null;

        var text = "Importado da planilha (aba \"" + parsed.SheetName + "\"):\n- " + string.Join("\n- ", parsed.Notes);
        return text.Length <= Month.NotesMaxLength ? text : text[..(Month.NotesMaxLength - 1)] + "…";
    }
}
