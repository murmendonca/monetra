namespace Monetra.Domain.Contracts.Services;

public interface ICurrentUserService
{
    /// <summary>Id do usuário no Supabase Auth (claim "sub").</summary>
    Guid UserId { get; }

    string Email { get; }
}
