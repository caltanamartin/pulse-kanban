using Pulse.Api.Auth;
using Pulse.Api.Health;
using Pulse.Application;
using Pulse.Infrastructure;
using Pulse.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

RequiredSettings.EnsurePresent(builder.Configuration, builder.Environment.IsDevelopment());

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddApplication();
builder.Services.AddPulseAuthentication(builder.Configuration);
builder.Services.AddPulseAntiforgery(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<PulseDbContext>("database");
builder.Services.AddSignalR();

var app = builder.Build();

// First, so everything after it sees the public scheme and host.
app.UseMiddleware<PublicBaseUrlMiddleware>();
app.UseAuthentication();
app.UseAuthorization();

if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
}

app.MapHealthEndpoints();
app.MapAuthEndpoints();

app.Run();

public partial class Program;
