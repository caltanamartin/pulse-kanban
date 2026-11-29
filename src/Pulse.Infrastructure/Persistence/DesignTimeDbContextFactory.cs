using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Pulse.Infrastructure.Persistence;

/// <summary>Used by <c>dotnet ef</c> only. Adding a migration never connects to this database.</summary>
internal sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<PulseDbContext>
{
    public PulseDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<PulseDbContext>()
            .UseNpgsql("Host=localhost;Port=5434;Database=pulse;Username=pulse;Password=pulse")
            .Options);
}
