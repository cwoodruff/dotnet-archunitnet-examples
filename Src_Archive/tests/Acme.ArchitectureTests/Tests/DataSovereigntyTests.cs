using Acme.ArchitectureTests.Rules;
using ArchUnitNET.xUnitV3;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// "Each microservice should own its related domain data model and domain logic
/// (sovereignty and decentralized data management)."
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Tier", "Blocking")]
public sealed class DataSovereigntyTests
{
    public static TheoryData<string> Services => ServiceData.All;

    [Theory]
    [MemberData(nameof(Services))]
    public void Database_contexts_live_only_in_infrastructure(string service) =>
        MicroserviceRules
            .DbContextMustLiveInInfrastructure(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void Only_infrastructure_touches_persistence(string service) =>
        MicroserviceRules
            .OnlyInfrastructureMayUsePersistence(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void Repositories_are_implemented_in_infrastructure(string service) =>
        MicroserviceRules
            .RepositoryImplementationsLiveInInfrastructure(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);
}
