using System.Net;
using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Pulse.Api.IntegrationTests.Persistence;

public class StartupMigrationTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task App_starts_and_stays_alive_when_the_database_is_unreachable()
    {
        await using var app = CreateApp("Host=127.0.0.1;Port=1;Database=x;Username=x;Password=x;Timeout=2");
        using var client = app.CreateClient();

        var response = await client.GetAsync("/health/live", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task App_does_not_start_when_a_migration_cannot_be_applied()
    {
        await using var postgres = new PostgreSqlBuilder("postgres:17").Build();
        await postgres.StartAsync(Ct);
        await using (var connection = new NpgsqlConnection(postgres.GetConnectionString()))
        {
            await connection.OpenAsync(Ct);
            await using var command = new NpgsqlCommand("CREATE TABLE \"Users\" (id int)", connection);
            await command.ExecuteNonQueryAsync(Ct);
        }

        await using var app = CreateApp(postgres.GetConnectionString());

        var start = () => app.CreateClient();

        start.Should().Throw<PostgresException>().Which.SqlState.Should().Be(PostgresErrorCodes.DuplicateTable);
    }

    private static WebApplicationFactory<Program> CreateApp(string connectionString) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:Pulse", connectionString).UseTestGitHubApp());
}
