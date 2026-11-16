using Monetra.Application.Common;

namespace Monetra.Application.Commands.Months;

public class DeleteMonthNoteCommand : BaseCommand<bool>
{
    public int WorkspaceId { get; init; }
    public int MonthId { get; init; }
    public int NoteId { get; init; }
}
