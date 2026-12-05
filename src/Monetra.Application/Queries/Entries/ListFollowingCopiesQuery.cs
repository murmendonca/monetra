using Monetra.Application.Common;
using Monetra.Application.Responses;

namespace Monetra.Application.Queries.Entries;

/// <summary>Cópias avulsas de um lançamento nos meses abertos seguintes (ver <see cref="Services.FollowingCopies"/>).</summary>
public class ListFollowingCopiesQuery : BaseQuery<IReadOnlyList<FollowingCopyResponse>>
{
    public int WorkspaceId { get; init; }
    public int EntryId { get; init; }
}
