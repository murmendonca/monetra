using Monetra.Application.Common;

namespace Monetra.Application.Commands.Duplicates;

/// <summary>Desfaz o "não é repetido": o par volta a ser marcado como possível repetição.</summary>
public class UndoDismissDuplicateCommand : BaseCommand<bool>
{
    public int WorkspaceId { get; init; }
    public int DismissalId { get; init; }
}
