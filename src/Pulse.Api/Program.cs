using Pulse.Api.Health;
using Pulse.Infrastructure;
using Pulse.Infrastructure.Persistence;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHealthChecks().AddDbContextCheck<PulseDbContext>("database");
builder.Services.AddSignalR();

var app = builder.Build();

if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    await app.Services.MigrateDatabaseAsync(app.Lifetime.ApplicationStopping);
}

app.MapHealthEndpoints();

app.Run();

public partial class Program;
