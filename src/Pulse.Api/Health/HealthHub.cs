using Microsoft.AspNetCore.SignalR;

namespace Pulse.Api.Health;

/// <summary>Minimal public hub used to check which SignalR transport works end to end.</summary>
public sealed class HealthHub : Hub
{
    public DateTimeOffset Ping() => DateTimeOffset.UtcNow;
}
