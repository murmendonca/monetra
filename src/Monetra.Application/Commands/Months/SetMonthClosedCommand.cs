using Monetra.Application.Common;

namespace Monetra.Application.Commands.Months;

/// <summary>Fecha (bloqueia alterações) ou reabre um mês.</summary>
public class SetMonthClosedCommand : BaseCommand<bool>
{
    public int WorkspaceId { get; init; }
    public int MonthId { get; init; }
    public bool Closed { get; init; }
}
