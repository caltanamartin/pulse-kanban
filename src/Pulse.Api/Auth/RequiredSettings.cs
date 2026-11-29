namespace Pulse.Api.Auth;

/// <summary>
/// Stops the startup when sign-in could not work. Without this, a missing GitHub credential turns
/// every request into a 500 (health checks included), and a missing public URL breaks sign-in
/// behind a TLS proxy, where the API would otherwise believe it is served over plain HTTP.
/// </summary>
public static class RequiredSettings
{
    public static void EnsurePresent(IConfiguration configuration, bool isDevelopment)
    {
        var problems = new List<string>();

        foreach (var key in new[] { "GitHub:ClientId", "GitHub:ClientSecret" })
        {
            if (string.IsNullOrWhiteSpace(configuration[key]))
            {
                problems.Add($"{key} is missing");
            }
        }

        var publicBaseUrl = configuration["App:PublicBaseUrl"];

        if (string.IsNullOrWhiteSpace(publicBaseUrl))
        {
            // Locally the API is reached directly, so the request already carries the right address.
            if (!isDevelopment)
            {
                problems.Add("App:PublicBaseUrl is missing (the address the browser visits, e.g. https://example.com)");
            }
        }
        else if (!Uri.TryCreate(publicBaseUrl, UriKind.Absolute, out var url)
            || (url.Scheme != Uri.UriSchemeHttp && url.Scheme != Uri.UriSchemeHttps))
        {
            problems.Add($"App:PublicBaseUrl must be an absolute http or https address, got '{publicBaseUrl}'");
        }

        if (problems.Count > 0)
        {
            throw new InvalidOperationException(
                "The API cannot start: " + string.Join("; ", problems) + ". "
                + "Set them with dotnet user-secrets locally, or as environment variables "
                + "(GitHub__ClientId, GitHub__ClientSecret, App__PublicBaseUrl) when deployed.");
        }
    }
}
