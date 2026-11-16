using System.Text.Json.Serialization;
using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Commands.Months;

/// <summary>Abre (cria) um mês, opcionalmente copiando os lançamentos do mês anterior como pendentes.</summary>
public class OpenMonthCommand : BaseCommand<MonthDetailResponse>
{
    [JsonIgnore]
    public int WorkspaceId { get; set; }

    public int Year { get; set; }
    public int Month { get; set; }
    public bool CopyFromPrevious { get; set; }
}
