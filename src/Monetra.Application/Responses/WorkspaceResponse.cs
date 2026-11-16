using Monetra.Domain.Enums;
using Monetra.Domain.Models.Workspaces;

namespace Monetra.Application.Responses;

public record WorkspaceResponse(int Id, string Name, WorkspaceRole Role, int MemberCount)
{
    public static WorkspaceResponse From(WorkspaceSummary s) => new(s.Id, s.Name, s.Role, s.MemberCount);
}
