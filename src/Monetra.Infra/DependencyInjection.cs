using Microsoft.Extensions.DependencyInjection;
using Monetra.Domain.Contracts;
using Monetra.Infra.Context;
using Monetra.Infra.Interceptors;
using Monetra.Infra.Repositories;

namespace Monetra.Infra;

public static class DependencyInjection
{
    public static IServiceCollection AddInfra(this IServiceCollection services, string connectionString)
    {
        services.AddScoped<UpdateAuditSaveChangesInterceptor>();
        services.AddDbContext<AppDbContext>((sp, options) =>
            AppDbContext.Configure(options, connectionString)
                .AddInterceptors(sp.GetRequiredService<UpdateAuditSaveChangesInterceptor>()));

        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Registra todo *Repository pela interface correspondente (ex.: WorkspaceRepository -> IWorkspaceRepository).
        services.Scan(scan => scan
            .FromAssemblyOf<WorkspaceRepository>()
            .AddClasses(c => c.Where(t => t.Name.EndsWith("Repository")))
            .AsMatchingInterface()
            .WithScopedLifetime());

        return services;
    }
}
