namespace Pulse.Api.Auth;

/// <summary>
/// Behind the frontend's proxy the API sees its own host. This makes redirects and cookies use
/// <c>App:PublicBaseUrl</c>, the address the browser actually visits.
/// </summary>
public sealed class PublicBaseUrlMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private readonly Uri? _publicBaseUrl = configuration["App:PublicBaseUrl"] is { Length: > 0 } url
        ? new Uri(url, UriKind.Absolute)
        : null;

    public Task InvokeAsync(HttpContext context)
    {
        if (_publicBaseUrl is not null)
        {
            context.Request.Scheme = _publicBaseUrl.Scheme;
            // Authority leaves the default port out, so the redirect_uri matches the registered one.
            context.Request.Host = new HostString(_publicBaseUrl.Authority);
        }

        return next(context);
    }
}
