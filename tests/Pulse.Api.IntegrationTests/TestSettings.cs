using Microsoft.AspNetCore.Hosting;

namespace Pulse.Api.IntegrationTests;

internal static class TestSettings
{
    /// <summary>The GitHub handler validates its credentials on every request, so every test host needs them.</summary>
    public static IWebHostBuilder UseTestGitHubApp(this IWebHostBuilder builder) =>
        builder
            .UseSetting("GitHub:ClientId", "test")
            .UseSetting("GitHub:ClientSecret", "test")
            .UseSetting("App:PublicBaseUrl", "https://localhost");
}
