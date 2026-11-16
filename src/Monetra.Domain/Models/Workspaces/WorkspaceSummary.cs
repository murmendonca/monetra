using Monetra.Domain.Enums;

namespace Monetra.Domain.Models.Workspaces;

public record WorkspaceSummary(int Id, string Name, WorkspaceRole Role, int MemberCount);
