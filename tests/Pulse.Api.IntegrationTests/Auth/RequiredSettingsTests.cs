using AwesomeAssertions;
using Microsoft.Extensions.Configuration;
using Pulse.Api.Auth;

namespace Pulse.Api.IntegrationTests.Auth;

public class RequiredSettingsTests
{
    private static readonly Dictionary<string, string?> Complete = new()
    {
        ["GitHub:ClientId"] = "id",
        ["GitHub:ClientSecret"] = "secret",
        ["App:PublicBaseUrl"] = "https://pulse.example.com",
    };

    [Fact]
    public void Complete_settings_pass_in_every_environment()
    {
        var configuration = Build(Complete);

        var development = () => RequiredSettings.EnsurePresent(configuration, isDevelopment: true);
        var production = () => RequiredSettings.EnsurePresent(configuration, isDevelopment: false);

        development.Should().NotThrow();
        production.Should().NotThrow();
    }

    [Theory]
    [InlineData("GitHub:ClientId")]
    [InlineData("GitHub:ClientSecret")]
    public void Missing_GitHub_credentials_stop_the_startup_even_in_development(string key)
    {
        var configuration = Build(Without(key));

        var act = () => RequiredSettings.EnsurePresent(configuration, isDevelopment: true);

        act.Should().Throw<InvalidOperationException>().WithMessage($"*{key}*");
    }

    [Fact]
    public void Missing_public_base_url_is_allowed_in_development()
    {
        var configuration = Build(Without("App:PublicBaseUrl"));

        var act = () => RequiredSettings.EnsurePresent(configuration, isDevelopment: true);

        act.Should().NotThrow();
    }

    [Fact]
    public void Missing_public_base_url_stops_the_startup_outside_development()
    {
        var configuration = Build(Without("App:PublicBaseUrl"));

        var act = () => RequiredSettings.EnsurePresent(configuration, isDevelopment: false);

        act.Should().Throw<InvalidOperationException>().WithMessage("*App:PublicBaseUrl*");
    }

    [Theory]
    [InlineData("pulse.example.com")]
    [InlineData("ftp://pulse.example.com")]
    public void Public_base_url_must_be_an_absolute_http_address(string url)
    {
        var configuration = Build(new Dictionary<string, string?>(Complete) { ["App:PublicBaseUrl"] = url });

        var act = () => RequiredSettings.EnsurePresent(configuration, isDevelopment: false);

        act.Should().Throw<InvalidOperationException>().WithMessage("*App:PublicBaseUrl*");
    }

    [Fact]
    public void Every_missing_setting_is_reported_at_once()
    {
        var configuration = Build([]);

        var act = () => RequiredSettings.EnsurePresent(configuration, isDevelopment: false);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*GitHub:ClientId*GitHub:ClientSecret*App:PublicBaseUrl*");
    }

    private static Dictionary<string, string?> Without(string key) =>
        new(Complete) { [key] = "" };

    private static IConfiguration Build(Dictionary<string, string?> values) =>
        new ConfigurationBuilder().AddInMemoryCollection(values).Build();
}
