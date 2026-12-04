using ClosedXML.Excel;

namespace Monetra.Application.Import;

/// <summary>Abre a planilha enviada pelo site. Arquivo que não é .xlsx válido vira mensagem, não erro 500.</summary>
public static class SpreadsheetFile
{
    public const long MaxBytes = 5 * 1024 * 1024;

    public const string InvalidMessage = "Não consegui ler o arquivo. Envie a planilha no formato .xlsx (Excel).";

    public static ParseResult? TryRead(Stream content)
    {
        try
        {
            using var workbook = new XLWorkbook(content);
            return SpreadsheetReader.Read(workbook);
        }
        catch (Exception ex) when (ex is not OperationCanceledException and not OutOfMemoryException)
        {
            return null;
        }
    }
}
