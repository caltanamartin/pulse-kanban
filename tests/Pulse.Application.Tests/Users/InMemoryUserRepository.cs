using Pulse.Application.Users;
using Pulse.Domain.Users;

namespace Pulse.Application.Tests.Users;

internal sealed class InMemoryUserRepository : IUserRepository
{
    public List<User> Users { get; } = [];

    public int SaveCount { get; private set; }

    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(Users.SingleOrDefault(user => user.Id == id));

    public Task<User?> FindByGitHubIdAsync(long gitHubId, CancellationToken ct) =>
        Task.FromResult(Users.SingleOrDefault(user => user.GitHubId == gitHubId));

    public void Add(User user) => Users.Add(user);

    public Task SaveChangesAsync(CancellationToken ct)
    {
        SaveCount++;
        return Task.CompletedTask;
    }
}
