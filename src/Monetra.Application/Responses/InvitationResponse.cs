using Monetra.Domain.Enums;
using Monetra.Domain.Models.Workspaces;

namespace Monetra.Application.Responses;

public record InvitationResponse(int Id, string Email, WorkspaceRole Role, DateTime ExpiresAt, string InvitedByName, DateTime CreatedAt)
{
    public static InvitationResponse From(InvitationSummary s) => new(s.Id, s.Email, s.Role, s.ExpiresAt, s.InvitedByName, s.CreatedAt);
}

/// <summary>Resultado de criar/reenviar convite: o link volta para o dono poder copiar e mandar por outro meio.</summary>
public record InvitationLinkResponse(int Id, string Email, WorkspaceRole Role, DateTime ExpiresAt, string Link, bool EmailSent);

/// <summary>Dados públicos do convite, exibidos antes do login.</summary>
public record InvitationPreviewResponse(string WorkspaceName, string InvitedByName, string Email, WorkspaceRole Role, DateTime ExpiresAt, bool Valid);
