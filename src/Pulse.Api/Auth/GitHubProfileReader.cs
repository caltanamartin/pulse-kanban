using System.Text.Json;
using Pulse.Application.Users;

namespace Pulse.Api.Auth;

public static class GitHubProfileReader
{
    /// <summary>Reads GitHub's <c>/user</c> payload; <paramref name="email"/> wins over the public one.</summary>
    public static GitHubProfile Read(JsonElement user, string? email) =>
        new(
            user.GetProperty("id").GetInt64(),
            Text(user, "login") ?? string.Empty,
            Text(user, "name"),
            Text(user, "avatar_url") ?? string.Empty,
            NullIfEmpty(email) ?? Text(user, "email"));

    private static string? Text(JsonElement user, string property) =>
        user.TryGetProperty(property, out var value) ? NullIfEmpty(value.GetString()) : null;

    private static string? NullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
}
