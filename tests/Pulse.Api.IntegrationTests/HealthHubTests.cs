using AwesomeAssertions;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR.Client;

namespace Pulse.Api.IntegrationTests;

public class HealthHubTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [Fact]
    public async Task Ping_returns_current_server_time()
    {
        await using var connection = new HubConnectionBuilder()
            .WithUrl(
                new Uri(factory.Server.BaseAddress, "/hubs/health"),
                options =>
                {
                    options.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
                    // The in-memory test server cannot upgrade to WebSockets through this handler.
                    options.Transports = HttpTransportType.LongPolling;
                })
            .Build();
        await connection.StartAsync(TestContext.Current.CancellationToken);

        var serverTime = await connection.InvokeAsync<DateTimeOffset>("Ping", TestContext.Current.CancellationToken);

        serverTime.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
    }
}
