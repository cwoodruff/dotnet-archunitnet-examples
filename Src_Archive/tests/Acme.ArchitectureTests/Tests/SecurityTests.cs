using Acme.ArchitectureTests.Rules;
using ArchUnitNET.xUnitV3;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// "Security design and implementation at multiple levels." These produce
/// continuously verified evidence for audit, rather than a periodic assertion
/// that nobody uses weak crypto.
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Tier", "Blocking")]
public sealed class SecurityTests
{
    public static TheoryData<string> Services => ServiceData.All;

    [Theory]
    [MemberData(nameof(Services))]
    public void No_broken_cryptographic_algorithms(string service) =>
        MicroserviceRules
            .NoBrokenCryptography(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void No_deprecated_or_off_standard_dependencies(string service) =>
        MicroserviceRules
            .NoForbiddenDependencies(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);
}
