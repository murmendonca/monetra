using Monetra.Domain.Enums;

namespace Monetra.Domain.Models.Workspaces;

public record InvitationSummary(int Id, string Email, WorkspaceRole Role, DateTime ExpiresAt, string InvitedByName, DateTime CreatedAt);
