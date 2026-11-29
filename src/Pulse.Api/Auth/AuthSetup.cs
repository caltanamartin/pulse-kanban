using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Pulse.Application.Users;

namespace Pulse.Api.Auth;

public static class AuthSetup
{
    public const string SessionCookie = "pulse.session";
    public const string AntiforgeryCookie = "pulse.af";
    public const string XsrfCookie = "XSRF-TOKEN";
    public const string XsrfHeader = "X-XSRF-TOKEN";

    /// <summary>Cookie sessions, with GitHub as the way to start one.</summary>
    public static IServiceCollection AddPulseAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = SessionCookie;
                options.Cookie.HttpOnly = true;
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                // Strict would drop the cookie on the way back from GitHub.
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.SlidingExpiration = true;
                // Without this the browser forgets the cookie on close, whatever its lifetime says.
                options.Events.OnSigningIn = context =>
                {
                    context.Properties.IsPersistent = true;

                    return Task.CompletedTask;
                };
                // An API answers with a status code; the web app decides where to send the person.
                options.Events.OnRedirectToLogin = context => Reject(context.Response, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => Reject(context.Response, StatusCodes.Status403Forbidden);
            })
            .AddGitHub(options =>
            {
                options.ClientId = configuration["GitHub:ClientId"] ?? string.Empty;
                options.ClientSecret = configuration["GitHub:ClientSecret"] ?? string.Empty;
                options.CallbackPath = "/api/auth/callback";
                // Makes the handler ask /user/emails for the primary address. It only does so when no
                // email claim exists yet, so the public one on the profile must not be mapped.
                options.Scope.Add("user:email");
                options.ClaimActions.Remove(ClaimTypes.Email);
                options.SaveTokens = false;
                options.Events.OnCreatingTicket = StartPulseSessionAsync;
                options.Events.OnRemoteFailure = RedirectToLoginAsync;
            });
        services.AddAuthorization();

        return services;
    }

    /// <summary>The second CSRF layer, matching the cookie and header Angular uses by default.</summary>
    public static IServiceCollection AddPulseAntiforgery(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Antiforgery refuses plain HTTP when Secure is mandatory, which is exactly the local dev
        // server. Everywhere else the cookie is always Secure.
        var servedOverHttp = configuration["App:PublicBaseUrl"]?
            .StartsWith("http://", StringComparison.OrdinalIgnoreCase) == true;

        services.AddAntiforgery(options =>
        {
            options.Cookie.Name = AntiforgeryCookie;
            options.Cookie.HttpOnly = true;
            options.Cookie.SecurePolicy = servedOverHttp
                ? CookieSecurePolicy.SameAsRequest
                : CookieSecurePolicy.Always;
            options.Cookie.SameSite = SameSiteMode.Strict;
            options.HeaderName = XsrfHeader;
        });

        return services;
    }

    // Stores the user and swaps GitHub's claims for Pulse's own id: nothing else goes in the cookie.
    private static async Task StartPulseSessionAsync(OAuthCreatingTicketContext context)
    {
        var profile = GitHubProfileReader.Read(context.User, context.Identity?.FindFirst(ClaimTypes.Email)?.Value);
        var recordLogin = context.HttpContext.RequestServices.GetRequiredService<RecordLogin>();
        var user = await recordLogin.ExecuteAsync(profile, context.HttpContext.RequestAborted);

        context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(PulseClaims.UserId, user.Id.ToString())],
            CookieAuthenticationDefaults.AuthenticationScheme));
    }

    private static Task RedirectToLoginAsync(RemoteFailureContext context)
    {
        context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>()
            .CreateLogger(typeof(AuthSetup))
            .LogWarning(context.Failure, "GitHub sign-in failed.");
        context.Response.Redirect("/login?error=github");
        context.HandleResponse();

        return Task.CompletedTask;
    }

    private static Task Reject(HttpResponse response, int statusCode)
    {
        response.StatusCode = statusCode;

        return Task.CompletedTask;
    }
}
