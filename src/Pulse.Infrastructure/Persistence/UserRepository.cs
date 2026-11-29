using Microsoft.EntityFrameworkCore;
using Pulse.Application.Users;
using Pulse.Domain.Users;

namespace Pulse.Infrastructure.Persistence;

internal sealed class UserRepository(PulseDbContext context) : IUserRepository
{
    public Task<User?> FindByIdAsync(Guid id, CancellationToken ct) =>
        context.Users.SingleOrDefaultAsync(user => user.Id == id, ct);

    public Task<User?> FindByGitHubIdAsync(long gitHubId, CancellationToken ct) =>
        context.Users.SingleOrDefaultAsync(user => user.GitHubId == gitHubId, ct);

    public void Add(User user) => context.Users.Add(user);

    public Task SaveChangesAsync(CancellationToken ct) => context.SaveChangesAsync(ct);
}
