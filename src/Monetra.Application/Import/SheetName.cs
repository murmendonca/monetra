using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Monetra.Application.Import;

/// <summary>Converte o nome da aba ("JANEIRO 2024", "ABRIL", "MARCO 2025") em ano/mês.</summary>
public static partial class SheetName
{
    /// <summary>Abas sem ano são as primeiras da planilha, de 2023 (confirmado).</summary>
    public const int YearForSheetsWithoutYear = 2023;

    private static readonly string[] Months =
        ["JANEIRO", "FEVEREIRO", "MARCO", "ABRIL", "MAIO", "JUNHO", "JULHO", "AGOSTO", "SETEMBRO", "OUTUBRO", "NOVEMBRO", "DEZEMBRO"];

    [GeneratedRegex(@"^(?<month>[A-Z]+)(\s+(?<year>\d{4}))?(?<copy>\s*\(\d+\))?$")]
    private static partial Regex Pattern();

    /// <summary>Retorna o mês da aba, ou nulo se não é uma aba mensal. <paramref name="isCopy"/> indica abas "(2)", "(3)".</summary>
    public static (int Year, int Month)? Parse(string name, out bool isCopy)
    {
        isCopy = false;
        var match = Pattern().Match(RemoveAccents(name.Trim().ToUpperInvariant()));
        if (!match.Success)
            return null;

        var index = Array.IndexOf(Months, match.Groups["month"].Value);
        if (index < 0)
            return null;

        isCopy = match.Groups["copy"].Success;
        var year = match.Groups["year"].Success ? int.Parse(match.Groups["year"].Value, CultureInfo.InvariantCulture) : YearForSheetsWithoutYear;
        return (year, index + 1);
    }

    private static string RemoveAccents(string text)
    {
        var normalized = text.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(normalized.Length);
        foreach (var c in normalized)
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                sb.Append(c);
        return sb.ToString().Normalize(NormalizationForm.FormC);
    }
}
