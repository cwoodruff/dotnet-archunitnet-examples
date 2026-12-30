using Acme.ArchitectureTests.Rules;
using ArchUnitNET.xUnitV3;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// Conventions that keep services observable and operationally sane in a
/// containerised deployment. These are proposed at Warning tier: they are real
/// defects, but they rarely justify blocking a pull request on day one.
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Tier", "Warning")]
public sealed class ConventionTests
{
    public static TheoryData<string> Services => ServiceData.All;

    [Theory]
    [MemberData(nameof(Services))]
    public void Public_async_methods_end_with_Async(string service) =>
        MicroserviceRules
            .AsyncMethodsAreNamedAsync(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void Services_log_through_ILogger_not_the_console(string service) =>
        MicroserviceRules
            .NoConsoleLogging(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);

    [Theory]
    [MemberData(nameof(Services))]
    public void HttpClient_is_never_constructed_directly(string service) =>
        MicroserviceRules
            .NoDirectHttpClientConstruction(ServiceData.Slice(service))
            .Check(Architecture.ServiceArchitecture.Services);
}
