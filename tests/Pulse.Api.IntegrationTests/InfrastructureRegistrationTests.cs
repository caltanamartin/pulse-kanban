using AwesomeAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Pulse.Infrastructure;

namespace Pulse.Api.IntegrationTests;

public class InfrastructureRegistrationTests
{
    [Fact]
    public void AddInfrastructure_throws_when_connection_string_is_missing()
    {
        var configuration = new ConfigurationBuilder().Build();

        var register = () => new ServiceCollection().AddInfrastructure(configuration);

        register.Should().Throw<InvalidOperationException>()
            .WithMessage("Connection string 'ConnectionStrings:Pulse' is not configured.");
    }
}
