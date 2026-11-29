using AwesomeAssertions;

namespace Pulse.Domain.Tests;

public class AssemblyMarkerTests
{
    [Fact]
    public void Domain_assembly_loads() =>
        typeof(AssemblyMarker).Assembly.GetName().Name.Should().Be("Pulse.Domain");
}
