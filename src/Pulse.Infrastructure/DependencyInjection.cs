using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pulse.Application.Users;
using Pulse.Infrastructure.Persistence;

namespace Pulse.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Pulse");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Connection string 'ConnectionStrings:Pulse' is not configured.");
        }

        services.AddDbContext<PulseDbContext>(options => options.UseNpgsql(connectionString));
        services.AddScoped<IUserRepository, UserRepository>();
        // The application name is part of the key purpose: changing it signs everyone out.
        services.AddDataProtection()
            .SetApplicationName("Pulse")
            .PersistKeysToDbContext<PulseDbContext>();

        return services;
    }
}
