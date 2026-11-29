namespace Pulse.Api.Auth;

public static class PulseClaims
{
    /// <summary>Pulse's own user id: the only thing the session cookie carries.</summary>
    public const string UserId = "pulse:user_id";
}
