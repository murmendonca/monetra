using Monetra.Application.Common;

namespace Monetra.Application.Commands.Entries;

public class DeleteEntryCommand : BaseCommand<bool>
{
    public int WorkspaceId { get; init; }
    public int EntryId { get; init; }
}
