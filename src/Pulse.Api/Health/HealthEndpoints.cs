using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Pulse.Api.Health;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        // Readiness: the process and its dependencies. Used by the status page.
        app.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = WriteResponseAsync });
        // Liveness: only the process, so the host does not restart the API when the database is down.
        app.MapHealthChecks(
            "/health/live",
            new HealthCheckOptions { Predicate = _ => false, ResponseWriter = WriteResponseAsync });
        app.MapHub<HealthHub>("/hubs/health");

        return app;
    }

    // Only statuses are exposed: the endpoint is public, so no descriptions or exception details.
    private static Task WriteResponseAsync(HttpContext context, HealthReport report) =>
        context.Response.WriteAsJsonAsync(
            new
            {
                Status = report.Status.ToString(),
                Checks = report.Entries.ToDictionary(entry => entry.Key, entry => entry.Value.Status.ToString()),
            },
            context.RequestAborted);
}
