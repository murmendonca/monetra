namespace Monetra.Domain.Contracts.Services;

/// <summary>Gera tokens de convite aleatórios e calcula o hash que é guardado no banco.</summary>
public interface IInvitationTokenService
{
    (string Token, string Hash) Create();

    string Hash(string token);
}
