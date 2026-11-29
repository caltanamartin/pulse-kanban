namespace Pulse.Application.Users;

/// <summary>What GitHub tells us about the person signing in.</summary>
public sealed record GitHubProfile(long GitHubId, string Login, string? Name, string AvatarUrl, string? Email);
