using ClosedXML.Excel;
using Microsoft.EntityFrameworkCore;
using Monetra.Application.Import;
using Monetra.Importer;
using Monetra.Infra.Context;

// Importa a planilha de gastos mensais para um espaço do Monetra.
//
//   dotnet run --project src/Monetra.Importer -- --file "Planilha de gastos mensais.xlsx" --email voce@exemplo.com
//
// Opções:
//   --file <caminho>       planilha .xlsx (obrigatório)
//   --email <e-mail>       conta dona do espaço; precisa ter entrado no site pelo menos uma vez (obrigatório)
//   --workspace <nome>     espaço de destino; criado se não existir (padrão: "Planilha")
//   --replace              substitui meses que já existem no espaço (padrão: pula)
//   --dry-run              só lê e gera o relatório, sem gravar
//   --connection <conn>    connection string (padrão: variável MONETRA_DB ou o banco do Supabase local)

const string LocalConnection = "Host=127.0.0.1;Port=54322;Database=postgres;Username=monetra_app;Password=monetra_app_local;SSL Mode=Disable";

var options = Args.Parse(args);
if (options.File is null || (options.Email is null && !options.DryRun))
{
    Console.WriteLine("Uso: --file <planilha.xlsx> --email <conta> [--workspace <nome>] [--replace] [--dry-run] [--connection <conn>]");
    return 1;
}

if (!File.Exists(options.File))
{
    Console.WriteLine($"Arquivo não encontrado: {options.File}");
    return 1;
}

Console.WriteLine($"Lendo {Path.GetFileName(options.File)}…");
ParseResult parsed;
using (var workbook = new XLWorkbook(options.File))
    parsed = SpreadsheetReader.Read(workbook);

Console.WriteLine($"{parsed.Months.Count} meses encontrados, {parsed.Skipped.Count} abas ignoradas.");

var results = new List<MonthImportResult>();
var workspaceName = options.Workspace ?? "Planilha";

if (options.DryRun)
{
    foreach (var month in parsed.Months)
        results.Add(new MonthImportResult(month, "simulação", month.Entries.Count,
            month.Entries.Where(e => e.Group == TargetGroup.Income).Sum(e => e.Amount),
            month.Entries.Where(e => e.Group != TargetGroup.Income).Sum(e => e.Amount)));
}
else
{
    var connection = options.Connection ?? Environment.GetEnvironmentVariable("MONETRA_DB") ?? LocalConnection;
    var builder = new DbContextOptionsBuilder<AppDbContext>();
    AppDbContext.Configure(builder, connection);
    await using var db = new AppDbContext(builder.Options);

    var email = options.Email!.Trim().ToLowerInvariant();
    var profile = await db.Profiles.FirstOrDefaultAsync(p => p.Email == email);
    if (profile is null)
    {
        Console.WriteLine($"Conta {email} não encontrada. Entre no site uma vez com ela e rode de novo.");
        return 1;
    }

    var importer = new DatabaseImporter(db);
    var (workspace, created) = await importer.EnsureWorkspaceAsync(profile.Id, workspaceName, CancellationToken.None);
    Console.WriteLine(created ? $"Espaço \"{workspaceName}\" criado." : $"Usando o espaço \"{workspaceName}\".");

    foreach (var month in parsed.Months)
    {
        var result = await importer.ImportMonthAsync(workspace, profile.Id, month, options.Replace, CancellationToken.None);
        results.Add(result);
        Console.WriteLine($"  {month.Month:00}/{month.Year} ({month.SheetName}): {result.Status}, {result.Entries} lançamentos");
    }
}

var reportDir = Path.Combine(Directory.GetCurrentDirectory(), "import-reports");
Directory.CreateDirectory(reportDir);
var reportPath = Path.Combine(reportDir, $"importacao-{DateTime.Now:yyyyMMdd-HHmmss}.md");
await File.WriteAllTextAsync(reportPath, Report.Build(options.File, workspaceName, results, parsed.Skipped));
Console.WriteLine($"\nRelatório de conferência: {reportPath}");
return 0;

internal record Args(string? File, string? Email, string? Workspace, bool Replace, bool DryRun, string? Connection)
{
    public static Args Parse(string[] args)
    {
        string? Value(string name) => args.SkipWhile(a => a != name).Skip(1).FirstOrDefault();
        return new Args(Value("--file"), Value("--email"), Value("--workspace"),
            args.Contains("--replace"), args.Contains("--dry-run"), Value("--connection"));
    }
}
