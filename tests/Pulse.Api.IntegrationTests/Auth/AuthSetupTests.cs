using AspNet.Security.OAuth.GitHub;
using AwesomeAssertions;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Pulse.Api.IntegrationTests.Auth;

public class AuthSetupTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    [Fact]
    public void Session_cookie_matches_the_security_rules()
    {
        var cookie = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        var gitHub = factory.Services.GetRequiredService<IOptionsMonitor<GitHubAuthenticationOptions>>()
            .Get(GitHubAuthenticationDefaults.AuthenticationScheme);

        cookie.Cookie.Name.Should().Be("pulse.session");
        cookie.Cookie.HttpOnly.Should().BeTrue();
        cookie.Cookie.SecurePolicy.Should().Be(CookieSecurePolicy.Always);
        cookie.Cookie.SameSite.Should().Be(SameSiteMode.Lax);
        cookie.ExpireTimeSpan.Should().Be(TimeSpan.FromDays(14));
        cookie.SlidingExpiration.Should().BeTrue();
        gitHub.SaveTokens.Should().BeFalse();
    }
}
