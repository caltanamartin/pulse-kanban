using System.Net;
using System.Text.Json;
using AwesomeAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pulse.Application.Users;
using Pulse.Domain.Users;
using Pulse.Infrastructure.Persistence;
using SameSiteMode = Microsoft.Net.Http.Headers.SameSiteMode;

namespace Pulse.Api.IntegrationTests.Auth;

public class AuthEndpointsTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Me_without_session_returns_401()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/me", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.Location.Should().BeNull();
    }

    [Fact]
    public async Task Me_with_session_returns_the_user()
    {
        var user = await SeedUserAsync(1001, "octocat", "The Octocat");
        using var client = CreateClient(user.Id);

        var response = await client.GetAsync("/api/me", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(Ct));
        var body = json.RootElement;
        body.EnumerateObject().Select(property => property.Name)
            .Should().BeEquivalentTo("id", "login", "name", "avatarUrl");
        body.GetProperty("id").GetGuid().Should().Be(user.Id);
        body.GetProperty("login").GetString().Should().Be("octocat");
        body.GetProperty("name").GetString().Should().Be("The Octocat");
        body.GetProperty("avatarUrl").GetString().Should().Be(user.AvatarUrl);

        var xsrf = response.SetCookie("XSRF-TOKEN");
        xsrf.Should().NotBeNull();
        xsrf!.HttpOnly.Should().BeFalse();
        xsrf.Secure.Should().BeTrue();
        xsrf.SameSite.Should().Be(SameSiteMode.Strict);
        xsrf.Path.ToString().Should().Be("/");

        var antiforgery = response.SetCookie("pulse.af");
        antiforgery.Should().NotBeNull();
        antiforgery!.HttpOnly.Should().BeTrue();
        antiforgery.Secure.Should().BeTrue();
        antiforgery.SameSite.Should().Be(SameSiteMode.Strict);
    }

    [Fact]
    public async Task Me_for_a_deleted_user_returns_401_and_ends_the_session()
    {
        using var client = CreateClient(Guid.NewGuid());

        var response = await client.GetAsync("/api/me", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        AssertExpired(response, "pulse.session");
    }

    [Fact]
    public async Task Me_works_behind_the_local_http_dev_server()
    {
        var user = await SeedUserAsync(1005, "local-dev", null);
        await using var local = factory.WithWebHostBuilder(
            builder => builder.UseSetting("App:PublicBaseUrl", "http://localhost:4200"));
        using var client = local.CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, user.Id.ToString());

        var response = await client.GetAsync("/api/me", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.SetCookie("XSRF-TOKEN").Should().NotBeNull();
    }

    [Fact]
    public async Task Data_protection_keys_are_stored_in_the_database()
    {
        var user = await SeedUserAsync(1004, "keys", null);
        using var client = CreateClient(user.Id);

        (await client.GetAsync("/api/me", Ct)).EnsureSuccessStatusCode();

        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<PulseDbContext>();
        (await context.DataProtectionKeys.CountAsync(Ct)).Should().BePositive();
    }

    [Fact]
    public async Task Logout_without_session_returns_401()
    {
        using var client = CreateClient();

        var response = await client.PostAsync("/api/auth/logout", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_without_antiforgery_header_returns_400()
    {
        var user = await SeedUserAsync(1002, "no-header", null);
        using var client = CreateClient(user.Id);
        (await client.GetAsync("/api/me", Ct)).EnsureSuccessStatusCode();

        var response = await client.PostAsync("/api/auth/logout", null, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        response.SetCookie("pulse.session").Should().BeNull();
    }

    [Fact]
    public async Task Logout_with_token_from_me_returns_204_and_clears_cookies()
    {
        var user = await SeedUserAsync(1003, "leaver", null);
        using var client = CreateClient(user.Id);
        var me = await client.GetAsync("/api/me", Ct);
        var token = Uri.UnescapeDataString(me.SetCookie("XSRF-TOKEN")!.Value.ToString());
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout");
        request.Headers.Add("X-XSRF-TOKEN", token);

        var response = await client.SendAsync(request, Ct);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        AssertExpired(response, "pulse.session");
        AssertExpired(response, "XSRF-TOKEN");
    }

    [Fact]
    public async Task Login_redirects_to_github_with_public_callback()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/auth/login", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        var location = response.Headers.Location!;
        location.GetLeftPart(UriPartial.Path).Should().Be("https://github.com/login/oauth/authorize");
        QueryHelpers.ParseQuery(location.Query)["redirect_uri"].ToString()
            .Should().Be("https://localhost/api/auth/callback");
    }

    [Fact]
    public async Task Callback_failure_redirects_to_login_with_error()
    {
        using var client = CreateClient();

        var response = await client.GetAsync("/api/auth/callback?error=access_denied&state=x", Ct);

        response.StatusCode.Should().Be(HttpStatusCode.Redirect);
        response.Headers.Location!.OriginalString.Should().Be("/login?error=github");
    }

    private static void AssertExpired(HttpResponseMessage response, string cookieName)
    {
        var cookie = response.SetCookie(cookieName);

        cookie.Should().NotBeNull($"the response should delete {cookieName}");
        cookie!.Expires.Should().NotBeNull();
        cookie.Expires!.Value.Should().BeBefore(DateTimeOffset.UtcNow);
    }

    private HttpClient CreateClient(Guid? userId = null)
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            BaseAddress = new Uri("https://localhost"),
        });

        if (userId is not null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.UserIdHeader, userId.ToString());
        }

        return client;
    }

    private async Task<User> SeedUserAsync(long gitHubId, string login, string? name)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var user = User.Register(gitHubId, login, name, "https://a/1.png", null, DateTimeOffset.UtcNow);
        users.Add(user);
        await users.SaveChangesAsync(Ct);

        return user;
    }
}
