using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Monetra.Api.Services;
using Monetra.Domain.Contracts.Services;

namespace Monetra.Api.Extensions;

/// <summary>
/// Valida o access token do Supabase Auth. As chaves públicas (JWKS) são obtidas automaticamente
/// via {Supabase:Url}/auth/v1/.well-known/openid-configuration.
/// </summary>
public static class AuthenticationExtension
{
    public static IServiceCollection AddSupabaseAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var supabaseUrl = configuration["Supabase:Url"]?.TrimEnd('/');
        if (string.IsNullOrWhiteSpace(supabaseUrl))
            throw new InvalidOperationException("Supabase:Url não configurada. Veja o README.");

        var issuer = $"{supabaseUrl}/auth/v1";

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = issuer;
                // O Supabase local (supabase start) roda em http://127.0.0.1; na nuvem é sempre https.
                options.RequireHttpsMetadata = issuer.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
                options.MapInboundClaims = false;
                options.TokenValidationParameters.ValidIssuer = issuer;
                options.TokenValidationParameters.ValidAudience = "authenticated";
                options.TokenValidationParameters.NameClaimType = "email";
            });

        // Tudo exige login, exceto o que for marcado com [AllowAnonymous].
        services.AddAuthorizationBuilder()
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        return services;
    }
}
