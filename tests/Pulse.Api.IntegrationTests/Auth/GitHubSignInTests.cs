using System.Net;
using System.Text;
using System.Text.Json;
using AspNet.Security.OAuth.GitHub;
using AwesomeAssertions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pulse.Infrastructure.Persistence;

namespace Pulse.Api.IntegrationTests.Auth;

/// <summary>The whole OAuth round trip, with GitHub's HTTP endpoints replaced by a stub.</summary>
public class GitHubSignInTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Signing_in_stores_the_primary_email_and_starts_a_persistent_session()
    {
        await using var app = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.Configure<GitHubAuthenticationOptions>(
                "GitHub", options => options.BackchannelHttpHandler = new FakeGitHub());
            services.PostConfigure<AuthenticationOptions>(
                options => options.DefaultAuthenticateScheme = CookieAuthenticationDefaults.AuthenticationScheme);
        }));
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
        });
        var login = await client.GetAsync("/api/auth/login", Ct);
        var state = QueryHelpers.ParseQuery(login.Headers.Location!.Query)["state"].ToString();

        var callback = await client.GetAsync(
            $"/api/auth/callback?code=abc&state={Uri.EscapeDataString(state)}", Ct);

        callback.StatusCode.Should().Be(HttpStatusCode.Redirect);
        callback.Headers.Location!.OriginalString.Should().Be("/");
        var session = callback.SetCookie("pulse.session");
        session.Should().NotBeNull();
        session!.HttpOnly.Should().BeTrue();
        session.Secure.Should().BeTrue();
        // Without an expiry the browser would drop the cookie when it closes.
        session.Expires.Should().NotBeNull();
        session.Expires!.Value.Should().BeCloseTo(DateTimeOffset.UtcNow.AddDays(14), TimeSpan.FromMinutes(5));

        var me = await client.GetAsync("/api/me", Ct);
        me.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await me.Content.ReadAsStringAsync(Ct));
        json.RootElement.GetProperty("login").GetString().Should().Be("octocat");

        await using var scope = app.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<PulseDbContext>();
        var user = await context.Users.SingleAsync(saved => saved.GitHubId == 583231, Ct);
        user.Id.Should().Be(json.RootElement.GetProperty("id").GetGuid());
        user.Email.Should().Be("primary@example.com");
    }

    private sealed class FakeGitHub : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var body = request.RequestUri!.AbsolutePath switch
            {
                "/login/oauth/access_token" => """{"access_token":"gho_fake","token_type":"bearer"}""",
                "/user" => """
                    {"id":583231,"login":"octocat","name":"The Octocat",
                     "avatar_url":"https://avatars.example/u/583231","email":"public@example.com"}
                    """,
                "/user/emails" => """
                    [{"email":"public@example.com","primary":false,"verified":true},
                     {"email":"primary@example.com","primary":true,"verified":true}]
                    """,
                var path => throw new InvalidOperationException($"Unexpected GitHub call: {path}"),
            };

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json"),
            });
        }
    }
}
