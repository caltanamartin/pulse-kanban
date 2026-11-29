using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Pulse.Api.IntegrationTests.Auth;
using Testcontainers.PostgreSql;

namespace Pulse.Api.IntegrationTests;

/// <summary>Hosts the API in memory against a real PostgreSQL container.</summary>
public sealed class PostgresApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17").Build();

    // Cookies marked Secure are only sent over HTTPS.
    public PostgresApiFactory() => ClientOptions.BaseAddress = new Uri("https://localhost");

    public async ValueTask InitializeAsync() => await _postgres.StartAsync();

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder) =>
        builder
            .UseSetting("ConnectionStrings:Pulse", _postgres.GetConnectionString())
            .UseTestGitHubApp()
            .ConfigureTestServices(services =>
            {
                services.AddAuthentication()
                    .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null);
                // Only authentication is faked; challenges still go through the real cookie handler.
                services.PostConfigure<AuthenticationOptions>(
                    options => options.DefaultAuthenticateScheme = TestAuthHandler.SchemeName);
            });
}
