using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Pulse.Api.IntegrationTests;

public class HealthEndpointTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private const string UnreachableDatabase =
        "Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2";

    [Fact]
    public async Task Health_returns_200_and_healthy_database_when_postgres_is_up()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        AssertJson(response);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        AssertHealth(body, "Healthy");
    }

    [Fact]
    public async Task Liveness_returns_200_without_checking_postgres()
    {
        await using var unreachable = CreateUnreachableApp();
        using var client = unreachable.CreateClient();

        var response = await client.GetAsync("/health/live", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        AssertJson(response);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        using var json = JsonDocument.Parse(body);
        json.RootElement.GetProperty("status").GetString().Should().Be("Healthy");
        json.RootElement.GetProperty("checks").EnumerateObject().Should().BeEmpty();
    }

    [Fact]
    public async Task Health_returns_503_and_unhealthy_database_when_postgres_is_unreachable()
    {
        await using var unreachable = CreateUnreachableApp();
        using var client = unreachable.CreateClient();

        var response = await client.GetAsync("/health", TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        AssertJson(response);
        var body = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        AssertHealth(body, "Unhealthy");
        body.Should().NotContain("Exception").And.NotContain("Npgsql");
    }

    private static WebApplicationFactory<Program> CreateUnreachableApp() =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseSetting("ConnectionStrings:Pulse", UnreachableDatabase);
            builder.UseSetting("Database:MigrateOnStartup", "false");
            builder.UseTestGitHubApp();
        });

    private static void AssertJson(HttpResponseMessage response)
    {
        var contentType = response.Content.Headers.ContentType;

        contentType.Should().NotBeNull();
        contentType!.MediaType.Should().Be("application/json");
    }

    private static void AssertHealth(string body, string expected)
    {
        using var json = JsonDocument.Parse(body);

        json.RootElement.GetProperty("status").GetString().Should().Be(expected);
        json.RootElement.GetProperty("checks").GetProperty("database").GetString().Should().Be(expected);
    }
}
