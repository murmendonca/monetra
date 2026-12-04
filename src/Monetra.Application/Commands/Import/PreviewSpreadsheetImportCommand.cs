using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Import;

/// <summary>Lê a planilha e mostra o que a importação faria, sem gravar nada.</summary>
public class PreviewSpreadsheetImportCommand : BaseCommand<SpreadsheetImportPreviewResponse>
{
    public int WorkspaceId { get; init; }
    public required Stream File { get; init; }
}
