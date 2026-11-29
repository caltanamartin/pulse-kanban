using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Pulse.Infrastructure.Persistence;

public static class DatabaseMigrator
{
    /// <summary>
    /// Applies pending migrations. An unreachable database is logged and skipped so the app can still start;
    /// a migration that fails against a reachable database stops the startup.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken ct)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<PulseDbContext>();

        try
        {
            await context.Database.MigrateAsync(ct);
        }
        catch (Exception exception) when (IsTransient(exception))
        {
            scope.ServiceProvider.GetRequiredService<ILogger<PulseDbContext>>().LogError(
                exception,
                "Database unreachable at startup; migrations were not applied. Restart once it is available.");
        }
    }

    // EF Core may wrap the driver exception, so look through the whole chain.
    private static bool IsTransient(Exception exception) =>
        exception is NpgsqlException { IsTransient: true }
        || (exception.InnerException is { } inner && IsTransient(inner));
}
