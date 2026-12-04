using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Import;

/// <summary>Importa os meses da planilha para o espaço. Meses que já existem são pulados, ou substituídos com <see cref="Replace"/>.</summary>
public class ImportSpreadsheetCommand : BaseCommand<SpreadsheetImportResponse>
{
    public int WorkspaceId { get; init; }
    public required Stream File { get; init; }

    /// <summary>Substitui meses que já existem (menos os fechados).</summary>
    public bool Replace { get; init; }

    /// <summary>Deixa de fora os meses depois do atual: fixos e parcelas cadastrados no Monetra preenchem esses meses sem lançamento em dobro.</summary>
    public bool OnlyUntilCurrentMonth { get; init; }
}
