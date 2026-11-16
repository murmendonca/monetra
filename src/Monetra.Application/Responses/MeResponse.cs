namespace Monetra.Application.Responses;

public record MeResponse(Guid UserId, string Email, string DisplayName, IReadOnlyList<WorkspaceResponse> Workspaces);
