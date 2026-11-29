using Microsoft.AspNetCore.Antiforgery;

namespace Pulse.Api.Auth;

/// <summary>Rejects writes that do not carry the token issued by <c>GET /api/me</c>.</summary>
public sealed class ValidateAntiforgeryFilter(IAntiforgery antiforgery) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(context.HttpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest();
        }

        return await next(context);
    }
}
