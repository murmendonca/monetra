using Monetra.Application.Common;

namespace Monetra.Application.Commands.Entries;

public class DeleteEntryCommand : BaseCommand<bool>
{
    public int WorkspaceId { get; init; }
    public int EntryId { get; init; }

    /// <summary>
    /// "Este e os próximos": também apaga o que vem depois, ainda não pago, em meses abertos. Num fixo ou
    /// parcelamento, encerra a série no mês anterior; num avulso, apaga as cópias dele nos meses seguintes.
    /// </summary>
    public bool IncludeFollowing { get; init; }
}
