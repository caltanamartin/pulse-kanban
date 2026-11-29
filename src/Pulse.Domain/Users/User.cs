namespace Pulse.Domain.Users;

/// <summary>A person who signs in with GitHub. <see cref="GitHubId"/> is their stable identity.</summary>
public sealed class User
{
    private User()
    {
    }

    public Guid Id { get; private set; }

    public long GitHubId { get; private set; }

    /// <summary>The GitHub user name, which its owner can change at any time.</summary>
    public string Login { get; private set; } = null!;

    public string? Name { get; private set; }

    public string AvatarUrl { get; private set; } = null!;

    /// <summary>The primary verified email, when GitHub shares one.</summary>
    public string? Email { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset LastLoginAt { get; private set; }

    public static User Register(
        long gitHubId,
        string login,
        string? name,
        string avatarUrl,
        string? email,
        DateTimeOffset now)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(gitHubId);

        var user = new User { Id = Guid.CreateVersion7(), GitHubId = gitHubId, CreatedAt = now };
        user.RecordLogin(login, name, avatarUrl, email, now);

        return user;
    }

    /// <summary>Refreshes the profile with what GitHub reports on each sign-in.</summary>
    public void RecordLogin(string login, string? name, string avatarUrl, string? email, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(login);
        ArgumentException.ThrowIfNullOrWhiteSpace(avatarUrl);

        Login = login;
        Name = name;
        AvatarUrl = avatarUrl;
        Email = email;
        LastLoginAt = now;
    }
}
