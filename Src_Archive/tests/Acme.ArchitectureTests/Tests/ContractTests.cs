using Acme.ArchitectureTests.Rules;
using ArchUnitNET.xUnitV3;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// "...evolve them autonomously while maintaining clear contracts between them."
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Tier", "Blocking")]
public sealed class ContractTests
{
    public static TheoryData<string> Services => ServiceData.All;

    [Theory]
    [MemberData(nameof(Services))]
    public void Integration_events_live_in_the_contracts_assembly(string service) =>
        MicroserviceRules
            .IntegrationEventsLiveInContracts(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void Integration_events_are_immutable(string service) =>
        MicroserviceRules
            .IntegrationEventsAreImmutable(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);
}
