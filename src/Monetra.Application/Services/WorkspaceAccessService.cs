using Monetra.Domain.Contracts.Repositories;
using Monetra.Domain.Contracts.Services;
using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Services;

public class WorkspaceAccessService(IWorkspaceMemberRepository memberRepository, ICurrentUserService currentUser)
    : IWorkspaceAccessService
{
    public const string NotFoundMessage = "Espaço não encontrado.";
    public const string ForbiddenMessage = "Você não tem permissão para esta ação neste espaço.";

    public async Task<Result> EnsureRoleAsync(int workspaceId, WorkspaceRole required, CancellationToken ct = default)
    {
        var member = await memberRepository.FindAsync(workspaceId, currentUser.UserId, ct);

        // Quem não é membro recebe "não encontrado", para não revelar que o espaço existe.
        if (member is null)
            return Result.NotFound(NotFoundMessage);

        return member.CanAtLeast(required) ? Result.Success() : Result.Forbidden(ForbiddenMessage);
    }
}
