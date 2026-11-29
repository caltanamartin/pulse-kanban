using Pulse.Domain.Users;

namespace Pulse.Application.Users;

public interface IUserRepository
{
    Task<User?> FindByIdAsync(Guid id, CancellationToken ct);

    Task<User?> FindByGitHubIdAsync(long gitHubId, CancellationToken ct);

    void Add(User user);

    Task SaveChangesAsync(CancellationToken ct);
}
