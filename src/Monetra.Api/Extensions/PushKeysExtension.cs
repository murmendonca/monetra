using System.Security.Cryptography;
using System.Text.Json;

namespace Monetra.Api.Extensions;

public static class PushKeysExtension
{
    private const string FileName = "push-keys.local.json";

    /// <summary>
    /// Em desenvolvimento, sem "Push:PublicKey" configurada, gera um par VAPID e guarda em push-keys.local.json
    /// (fora do git), para os avisos funcionarem localmente sem configurar nada. Em produção as chaves vêm da configuração.
    /// </summary>
    public static void AddDevelopmentPushKeys(this WebApplicationBuilder builder)
    {
        if (!builder.Environment.IsDevelopment() || !string.IsNullOrWhiteSpace(builder.Configuration["Push:PublicKey"]))
            return;

        var path = Path.Combine(builder.Environment.ContentRootPath, FileName);
        if (!File.Exists(path))
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var p = key.ExportParameters(includePrivateParameters: true);
            var keys = new
            {
                Push = new
                {
                    PublicKey = Base64Url([0x04, .. p.Q.X!, .. p.Q.Y!]),
                    PrivateKey = Base64Url(p.D!)
                }
            };
            File.WriteAllText(path, JsonSerializer.Serialize(keys, new JsonSerializerOptions { WriteIndented = true }));
        }

        builder.Configuration.AddJsonFile(path, optional: true);
    }

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
