using Monetra.Domain.Enums;
using Monetra.Domain.Models.Workspaces;

namespace Monetra.Application.Responses;

public record WorkspaceMemberResponse(Guid UserId, string DisplayName, string Email, WorkspaceRole Role, DateTime JoinedAt)
{
    public static WorkspaceMemberResponse From(WorkspaceMemberSummary s) =>
        new(s.UserId, s.DisplayName, s.Email, s.Role, s.JoinedAt);
}
