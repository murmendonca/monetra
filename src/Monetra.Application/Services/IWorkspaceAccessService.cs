using Monetra.Domain.Enums;
using Monetra.Domain.Models;

namespace Monetra.Application.Services;

/// <summary>
/// Verifica se o usuário logado participa do espaço com o papel mínimo exigido.
/// Toda operação sobre dados de um espaço deve passar por aqui.
/// </summary>
public interface IWorkspaceAccessService
{
    Task<Result> EnsureRoleAsync(int workspaceId, WorkspaceRole required, CancellationToken ct = default);
}
