using Acme.ArchitectureTests.Rules;
using ArchUnitNET.xUnitV3;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// Dependencies point inward. Each service is internally layered even though
/// services share nothing with each other.
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Tier", "Blocking")]
public sealed class LayeringTests
{
    public static TheoryData<string> Services => ServiceData.All;

    [Theory]
    [MemberData(nameof(Services))]
    public void Domain_does_not_depend_on_outer_layers(string service) =>
        MicroserviceRules
            .DomainMustNotDependOnOuterLayers(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void Domain_is_free_of_infrastructure_concerns(string service) =>
        MicroserviceRules
            .DomainMustBeInfrastructureIgnorant(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void Application_does_not_depend_on_infrastructure(string service) =>
        MicroserviceRules
            .ApplicationMustNotDependOnInfrastructure(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void Application_holds_no_transport_concerns(string service) =>
        MicroserviceRules
            .ApplicationMustNotDependOnWebHost(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void Nothing_depends_on_the_api_layer(string service) =>
        MicroserviceRules
            .NothingMayDependOnTheApiLayer(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);
}
