using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Monetra.Domain.Contracts.Services;
using Monetra.Infra.Email;
using Monetra.Infra.Services;
using Monetra.Domain.Contracts;
using Monetra.Infra.Context;
using Monetra.Infra.Interceptors;
using Monetra.Infra.Push;
using Monetra.Infra.Repositories;

namespace Monetra.Infra;

public static class DependencyInjection
{
    public static IServiceCollection AddInfra(this IServiceCollection services, string connectionString, IConfiguration configuration)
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

        services.AddSingleton<IInvitationTokenService, InvitationTokenService>();
        AddEmail(services, configuration);

        services.Configure<PushSettings>(configuration.GetSection(PushSettings.Section));
        services.AddHttpClient<IPushSender, WebPushSender>();

        return services;
    }

    private static void AddEmail(IServiceCollection services, IConfiguration configuration)
    {
        var section = configuration.GetSection(EmailSettings.Section);
        services.Configure<EmailSettings>(section);
        var settings = section.Get<EmailSettings>() ?? new EmailSettings();

        if (!string.IsNullOrWhiteSpace(settings.Resend.ApiKey))
            services.AddHttpClient<IEmailSender, ResendEmailSender>();
        else if (!string.IsNullOrWhiteSpace(settings.Smtp.Host))
            services.AddScoped<IEmailSender, SmtpEmailSender>();
        else
            services.AddScoped<IEmailSender, LogEmailSender>();
    }
}
