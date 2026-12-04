using MediatR;
using Microsoft.AspNetCore.Mvc;
using Monetra.Application.Commands.Import;
using Monetra.Application.Import;

namespace Monetra.Api.Controllers;

/// <summary>Importação da planilha de gastos mensais (.xlsx) para o espaço.</summary>
[Route("api/v1/workspaces/{workspaceId:int}/import")]
[RequestSizeLimit(SpreadsheetFile.MaxBytes + 64 * 1024)]
public class ImportController(IMediator mediator) : BaseController
{
    /// <summary>Lê a planilha e mostra, mês a mês, o que seria importado. Não grava nada.</summary>
    [HttpPost("preview")]
    public async Task<IActionResult> PreviewAsync([FromRoute] int workspaceId, IFormFile? file, CancellationToken ct)
    {
        if (Invalid(file) is { } error)
            return error;

        await using var stream = file!.OpenReadStream();
        return HandleResult(await mediator.Send(new PreviewSpreadsheetImportCommand { WorkspaceId = workspaceId, File = stream }, ct));
    }

    /// <summary>Importa os meses da planilha. Com "replace", substitui os meses que já existem (menos os fechados); com "onlyUntilCurrentMonth", deixa de fora os meses futuros.</summary>
    [HttpPost]
    public async Task<IActionResult> ImportAsync([FromRoute] int workspaceId, IFormFile? file, [FromForm] bool replace, [FromForm] bool onlyUntilCurrentMonth, CancellationToken ct)
    {
        if (Invalid(file) is { } error)
            return error;

        await using var stream = file!.OpenReadStream();
        return HandleResult(await mediator.Send(new ImportSpreadsheetCommand { WorkspaceId = workspaceId, File = stream, Replace = replace, OnlyUntilCurrentMonth = onlyUntilCurrentMonth }, ct));
    }

    private ObjectResult? Invalid(IFormFile? file)
    {
        string? message = file switch
        {
            null or { Length: 0 } => "Escolha a planilha (.xlsx).",
            { Length: > SpreadsheetFile.MaxBytes } => "A planilha passa de 5 MB.",
            _ when !file.FileName.EndsWith(".xlsx", StringComparison.OrdinalIgnoreCase) => "Envie a planilha no formato .xlsx (Excel).",
            _ => null
        };

        if (message is null)
            return null;

        var details = new ProblemDetails { Status = StatusCodes.Status400BadRequest, Title = "Operação inválida", Instance = Request.Path };
        details.Extensions["errors"] = new[] { message };
        return BadRequest(details);
    }
}
