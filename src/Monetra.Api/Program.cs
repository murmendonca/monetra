using Monetra.Api.Extensions;
using Monetra.Api.Workers;
using Monetra.Application;
using Monetra.Infra;
using Scalar.AspNetCore;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, logger) => logger.ReadFrom.Configuration(context.Configuration));

var connectionString = builder.Configuration.GetConnectionString("Monetra");
if (string.IsNullOrWhiteSpace(connectionString))
    throw new InvalidOperationException("ConnectionStrings:Monetra não configurada. Veja o README.");

builder.AddDevelopmentPushKeys();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddApplication();
builder.Services.AddInfra(connectionString, builder.Configuration);
builder.Services.Configure<Monetra.Application.Common.AppSettings>(builder.Configuration.GetSection(Monetra.Application.Common.AppSettings.Section));
builder.Services.AddSupabaseAuthentication(builder.Configuration);
builder.Services.AddCorsConfiguration(builder.Configuration);
builder.Services.AddApiControllers();
builder.Services.AddHostedService<DueReminderWorker>();

var app = builder.Build();

app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseSerilogRequestLogging();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
    app.MapScalarApiReference().AllowAnonymous();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapHealthChecks("/health").AllowAnonymous();
app.MapControllers();

app.Run();
