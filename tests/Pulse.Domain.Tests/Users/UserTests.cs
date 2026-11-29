using AwesomeAssertions;
using Pulse.Domain.Users;

namespace Pulse.Domain.Tests.Users;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Register_sets_all_fields_and_both_timestamps()
    {
        var user = User.Register(42, "octocat", "The Octocat", "https://a/1.png", "o@x.com", Now);

        user.Id.Should().NotBe(Guid.Empty);
        user.GitHubId.Should().Be(42);
        user.Login.Should().Be("octocat");
        user.Name.Should().Be("The Octocat");
        user.AvatarUrl.Should().Be("https://a/1.png");
        user.Email.Should().Be("o@x.com");
        user.CreatedAt.Should().Be(Now);
        user.LastLoginAt.Should().Be(Now);
    }

    [Fact]
    public void Register_allows_missing_name_and_email()
    {
        var user = User.Register(42, "octocat", null, "https://a/1.png", null, Now);

        user.Name.Should().BeNull();
        user.Email.Should().BeNull();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Register_rejects_non_positive_github_id(long gitHubId)
    {
        var register = () => User.Register(gitHubId, "octocat", null, "https://a/1.png", null, Now);

        register.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Register_rejects_blank_login(string login)
    {
        var register = () => User.Register(42, login, null, "https://a/1.png", null, Now);

        register.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Register_rejects_blank_avatar(string avatarUrl)
    {
        var register = () => User.Register(42, "octocat", null, avatarUrl, null, Now);

        register.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void RecordLogin_updates_profile_and_last_login_but_keeps_id_and_created_at()
    {
        var user = User.Register(42, "octocat", "The Octocat", "https://a/1.png", "o@x.com", Now);
        var id = user.Id;
        var later = Now.AddDays(1);

        user.RecordLogin("octo-renamed", null, "https://a/2.png", null, later);

        user.Id.Should().Be(id);
        user.GitHubId.Should().Be(42);
        user.Login.Should().Be("octo-renamed");
        user.Name.Should().BeNull();
        user.AvatarUrl.Should().Be("https://a/2.png");
        user.Email.Should().BeNull();
        user.CreatedAt.Should().Be(Now);
        user.LastLoginAt.Should().Be(later);
    }
}
