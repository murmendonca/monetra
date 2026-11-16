using System.Text.Json.Serialization;
using Microsoft.AspNetCore.HttpOverrides;
using Monetra.Api.Middlewares;

namespace Monetra.Api.Extensions;

public static class ControllerExtension
{
    public static IServiceCollection AddApiControllers(this IServiceCollection services)
    {
        services.AddControllers()
            .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

        services.AddProblemDetails();
        services.AddExceptionHandler<ExceptionHandler>();
        services.AddOpenApi();
        services.AddHealthChecks();

        // Atrás do Nginx na VPS: respeita X-Forwarded-For / X-Forwarded-Proto.
        services.Configure<ForwardedHeadersOptions>(options =>
        {
            options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
            options.KnownIPNetworks.Clear();
            options.KnownProxies.Clear();
        });

        return services;
    }
}
