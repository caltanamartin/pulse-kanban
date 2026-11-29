using Microsoft.Net.Http.Headers;

namespace Pulse.Api.IntegrationTests.Auth;

internal static class Cookies
{
    public static SetCookieHeaderValue? SetCookie(this HttpResponseMessage response, string name) =>
        response.Headers.TryGetValues(HeaderNames.SetCookie, out var values)
            ? SetCookieHeaderValue.ParseList([.. values]).SingleOrDefault(cookie => cookie.Name == name)
            : null;
}
