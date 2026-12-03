using FluentValidation;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Monetra.Application.Common.Behaviors;
using Monetra.Application.Services;

namespace Monetra.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var assembly = typeof(DependencyInjection).Assembly;

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(assembly));
        services.AddTransient(typeof(IPipelineBehavior<,>), typeof(ValidationBehavior<,>));
        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<IWorkspaceAccessService, WorkspaceAccessService>();
        services.AddScoped<IMonthEntryGenerator, MonthEntryGenerator>();
        services.AddScoped<IInvitationSender, InvitationSender>();
        services.AddScoped<IDueReminderService, DueReminderService>();

        return services;
    }
}
