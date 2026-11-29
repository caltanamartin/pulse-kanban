using System.Text.Json;
using AwesomeAssertions;
using Pulse.Api.Auth;
using Pulse.Application.Users;

namespace Pulse.Api.IntegrationTests.Auth;

public class GitHubProfileReaderTests
{
    private static GitHubProfile Read(string json, string? email)
    {
        using var document = JsonDocument.Parse(json);

        return GitHubProfileReader.Read(document.RootElement, email);
    }

    [Fact]
    public void Reads_the_full_payload()
    {
        var profile = Read(
            """{"id":42,"login":"octocat","name":"The Octocat","avatar_url":"https://a/1.png","email":"o@x.com"}""",
            null);

        profile.Should().Be(new GitHubProfile(42, "octocat", "The Octocat", "https://a/1.png", "o@x.com"));
    }

    [Theory]
    [InlineData("""{"id":42,"login":"octocat","name":null,"avatar_url":"https://a/1.png","email":null}""")]
    [InlineData("""{"id":42,"login":"octocat","avatar_url":"https://a/1.png"}""")]
    public void Missing_name_and_email_become_null(string json)
    {
        var profile = Read(json, null);

        profile.Name.Should().BeNull();
        profile.Email.Should().BeNull();
    }

    [Fact]
    public void Email_argument_wins_over_the_payload()
    {
        var profile = Read(
            """{"id":42,"login":"octocat","avatar_url":"https://a/1.png","email":"public@x.com"}""",
            "primary@x.com");

        profile.Email.Should().Be("primary@x.com");
    }

    [Fact]
    public void Empty_strings_become_null()
    {
        var profile = Read(
            """{"id":42,"login":"octocat","name":"","avatar_url":"https://a/1.png","email":""}""",
            "");

        profile.Name.Should().BeNull();
        profile.Email.Should().BeNull();
    }
}
