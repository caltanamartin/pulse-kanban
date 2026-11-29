using AwesomeAssertions;
using Pulse.Application.Users;
using Pulse.Domain.Users;

namespace Pulse.Application.Tests.Users;

public class RecordLoginTests
{
    private static readonly DateTimeOffset Earlier = new(2026, 11, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    private readonly InMemoryUserRepository _users = new();

    private Task<User> SignInAsync(GitHubProfile profile) =>
        new RecordLogin(_users, new FixedTimeProvider(Now))
            .ExecuteAsync(profile, TestContext.Current.CancellationToken);

    [Fact]
    public async Task First_login_registers_a_new_user()
    {
        var user = await SignInAsync(new GitHubProfile(42, "octocat", "The Octocat", "https://a/1.png", "o@x.com"));

        user.GitHubId.Should().Be(42);
        user.Login.Should().Be("octocat");
        user.Name.Should().Be("The Octocat");
        user.AvatarUrl.Should().Be("https://a/1.png");
        user.Email.Should().Be("o@x.com");
        user.CreatedAt.Should().Be(Now);
        _users.Users.Should().ContainSingle().Which.Should().BeSameAs(user);
        _users.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Next_login_updates_the_same_user_matched_by_github_id()
    {
        var existing = User.Register(42, "octocat", "The Octocat", "https://a/1.png", "o@x.com", Earlier);
        _users.Add(existing);

        var user = await SignInAsync(new GitHubProfile(42, "octo-renamed", null, "https://a/2.png", null));

        user.Id.Should().Be(existing.Id);
        user.Login.Should().Be("octo-renamed");
        user.Name.Should().BeNull();
        user.CreatedAt.Should().Be(Earlier);
        user.LastLoginAt.Should().Be(Now);
        _users.Users.Should().ContainSingle();
        _users.SaveCount.Should().Be(1);
    }

    [Fact]
    public async Task Login_with_another_github_id_creates_another_user()
    {
        var existing = User.Register(42, "octocat", null, "https://a/1.png", null, Earlier);
        _users.Add(existing);

        var user = await SignInAsync(new GitHubProfile(43, "hubot", null, "https://a/3.png", null));

        user.Id.Should().NotBe(existing.Id);
        _users.Users.Should().HaveCount(2);
        _users.SaveCount.Should().Be(1);
    }
}
