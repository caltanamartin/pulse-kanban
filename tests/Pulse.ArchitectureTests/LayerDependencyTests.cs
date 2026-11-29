using System.Reflection;
using AwesomeAssertions;
using NetArchTest.Rules;

namespace Pulse.ArchitectureTests;

public class LayerDependencyTests
{
    [Fact]
    public void Domain_has_no_dependency_on_other_layers() =>
        AssertNoDependency(
            typeof(Domain.AssemblyMarker).Assembly,
            "Pulse.Application",
            "Pulse.Infrastructure",
            "Pulse.Agent",
            "Pulse.Api",
            "Microsoft.EntityFrameworkCore");

    [Fact]
    public void Application_does_not_depend_on_Infrastructure_Agent_or_Api() =>
        AssertNoDependency(
            typeof(Application.AssemblyMarker).Assembly,
            "Pulse.Infrastructure",
            "Pulse.Agent",
            "Pulse.Api");

    [Fact]
    public void Agent_does_not_depend_on_Infrastructure_or_Api() =>
        AssertNoDependency(
            typeof(Agent.AssemblyMarker).Assembly,
            "Pulse.Infrastructure",
            "Pulse.Api");

    private static void AssertNoDependency(Assembly assembly, params string[] forbidden)
    {
        var result = Types.InAssembly(assembly).ShouldNot().HaveDependencyOnAny(forbidden).GetResult();

        result.IsSuccessful.Should().BeTrue(string.Join(", ", result.FailingTypeNames ?? []));
    }
}
