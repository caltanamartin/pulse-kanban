using Pulse.Domain.Users;

namespace Pulse.Application.Users;

/// <summary>Registers a first sign-in or refreshes the profile of a returning user.</summary>
public sealed class RecordLogin(IUserRepository users, TimeProvider clock)
{
    public async Task<User> ExecuteAsync(GitHubProfile profile, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var user = await users.FindByGitHubIdAsync(profile.GitHubId, ct);

        if (user is null)
        {
            user = User.Register(
                profile.GitHubId, profile.Login, profile.Name, profile.AvatarUrl, profile.Email, now);
            users.Add(user);
        }
        else
        {
            user.RecordLogin(profile.Login, profile.Name, profile.AvatarUrl, profile.Email, now);
        }

        await users.SaveChangesAsync(ct);

        return user;
    }
}
