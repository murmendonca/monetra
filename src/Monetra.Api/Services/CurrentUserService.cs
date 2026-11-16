using Monetra.Domain.Contracts.Services;

namespace Monetra.Api.Services;

/// <summary>Lê o usuário do token do Supabase Auth (claims "sub" e "email").</summary>
public class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public Guid UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst("sub")?.Value, out var id)
            ? id
            : throw new UnauthorizedAccessException("Usuário não autenticado.");

    public string Email => accessor.HttpContext?.User.FindFirst("email")?.Value ?? string.Empty;
}
