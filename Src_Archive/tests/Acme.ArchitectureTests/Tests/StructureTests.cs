using Acme.ArchitectureTests.Rules;
using ArchUnitNET.xUnitV3;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// Structural health of each service's own module graph.
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Tier", "Blocking")]
public sealed class StructureTests
{
    public static TheoryData<string> Services => ServiceData.All;

    [Theory]
    [MemberData(nameof(Services))]
    public void Service_layers_are_free_of_dependency_cycles(string service) =>
        MicroserviceRules
            .NoCyclesWithinService(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);
}
