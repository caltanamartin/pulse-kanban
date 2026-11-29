using System.Security.Claims;
using AspNet.Security.OAuth.GitHub;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Pulse.Application.Users;

namespace Pulse.Api.Auth;

public static class AuthEndpoints
{
    /// <summary><c>/api/auth/callback</c> is not here: the GitHub handler answers it.</summary>
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/api");

        api.MapGet("/auth/login", () => Results.Challenge(
            new AuthenticationProperties { RedirectUri = "/" },
            [GitHubAuthenticationDefaults.AuthenticationScheme]));
        api.MapGet("/me", GetCurrentUserAsync).RequireAuthorization();
        // Without the cast, a handler that only takes HttpContext binds as a raw RequestDelegate
        // and its result is thrown away.
        api.MapPost("/auth/logout", (Delegate)LogoutAsync)
            .RequireAuthorization()
            .AddEndpointFilter<ValidateAntiforgeryFilter>();

        return app;
    }

    private static async Task<IResult> GetCurrentUserAsync(
        HttpContext context,
        IUserRepository users,
        IAntiforgery antiforgery,
        CancellationToken ct)
    {
        var user = Guid.TryParse(context.User.FindFirstValue(PulseClaims.UserId), out var id)
            ? await users.FindByIdAsync(id, ct)
            : null;

        if (user is null)
        {
            await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            return Results.Unauthorized();
        }

        // Readable by the web app, which echoes it back in a header on every write.
        var tokens = antiforgery.GetAndStoreTokens(context);
        context.Response.Cookies.Append(AuthSetup.XsrfCookie, tokens.RequestToken!, XsrfCookieOptions());

        return Results.Ok(new CurrentUserResponse(user.Id, user.Login, user.Name, user.AvatarUrl));
    }

    private static async Task<IResult> LogoutAsync(HttpContext context)
    {
        await context.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        context.Response.Cookies.Delete(AuthSetup.XsrfCookie, XsrfCookieOptions());

        return Results.NoContent();
    }

    private static CookieOptions XsrfCookieOptions() => new()
    {
        HttpOnly = false,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true,
    };

    private sealed record CurrentUserResponse(Guid Id, string Login, string? Name, string AvatarUrl);
}
