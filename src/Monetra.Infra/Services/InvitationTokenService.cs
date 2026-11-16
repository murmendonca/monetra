using System.Security.Cryptography;
using System.Text;
using Monetra.Domain.Contracts.Services;

namespace Monetra.Infra.Services;

/// <summary>Token de 256 bits em base64url; no banco fica só o SHA-256 (hex).</summary>
public class InvitationTokenService : IInvitationTokenService
{
    public (string Token, string Hash) Create()
    {
        var token = Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
        return (token, Hash(token));
    }

    public string Hash(string token) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token ?? string.Empty)));

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
