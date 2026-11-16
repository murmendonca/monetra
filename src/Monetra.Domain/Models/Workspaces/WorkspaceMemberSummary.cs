using Monetra.Domain.Enums;

namespace Monetra.Domain.Models.Workspaces;

public record WorkspaceMemberSummary(Guid UserId, string DisplayName, string Email, WorkspaceRole Role, DateTime JoinedAt);
