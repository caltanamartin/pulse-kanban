using AwesomeAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Pulse.Application.Users;
using Pulse.Domain.Users;
using Pulse.Infrastructure.Persistence;

namespace Pulse.Api.IntegrationTests.Persistence;

public class UserRepositoryTests(PostgresApiFactory factory) : IClassFixture<PostgresApiFactory>
{
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Saved_user_is_found_by_id_and_by_github_id()
    {
        var user = User.Register(100, "octocat", "The Octocat", "https://a/1.png", "o@x.com", Now);
        await SaveAsync(user);

        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();

        var byId = await users.FindByIdAsync(user.Id, Ct);
        var byGitHubId = await users.FindByGitHubIdAsync(100, Ct);

        byId.Should().BeEquivalentTo(user);
        byGitHubId.Should().BeEquivalentTo(user);
        (await users.FindByIdAsync(Guid.NewGuid(), Ct)).Should().BeNull();
        (await users.FindByGitHubIdAsync(999, Ct)).Should().BeNull();
    }

    [Fact]
    public async Task Two_users_with_the_same_github_id_violate_the_unique_index()
    {
        await SaveAsync(User.Register(200, "first", null, "https://a/1.png", null, Now));

        var saveDuplicate = () => SaveAsync(User.Register(200, "second", null, "https://a/2.png", null, Now));

        await saveDuplicate.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Startup_migrations_create_users_and_data_protection_tables()
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<PulseDbContext>();

        var tables = await context.Database
            .SqlQuery<string>(
                $"SELECT table_name AS \"Value\" FROM information_schema.tables WHERE table_schema = 'public'")
            .ToListAsync(Ct);

        tables.Should().Contain(["Users", "DataProtectionKeys"]);
    }

    private async Task SaveAsync(User user)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        users.Add(user);
        await users.SaveChangesAsync(Ct);
    }
}
