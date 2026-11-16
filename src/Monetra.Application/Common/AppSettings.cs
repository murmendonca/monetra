namespace Monetra.Application.Common;

/// <summary>Configurações da aplicação usadas na camada Application (seção "App").</summary>
public class AppSettings
{
    public const string Section = "App";

    /// <summary>URL pública do site (front), usada nos links enviados por e-mail.</summary>
    public string BaseUrl { get; set; } = "http://localhost:5173";
}
