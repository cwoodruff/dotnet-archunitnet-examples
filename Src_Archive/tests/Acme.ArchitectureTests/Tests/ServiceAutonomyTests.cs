using Acme.ArchitectureTests.Architecture;
using Acme.ArchitectureTests.Rules;
using ArchUnitNET.xUnitV3;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// The rules that define this as a microservice solution rather than a
/// distributed monolith. If only these ran, the suite would still be worth
/// having.
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Tier", "Blocking")]
public sealed class ServiceAutonomyTests
{
    public static TheoryData<string, string> ServicePairs
    {
        get
        {
            var data = new TheoryData<string, string>();

            foreach (var (from, to) in ServiceArchitecture.SlicePairs)
            {
                data.Add(from.Name, to.Name);
            }

            return data;
        }
    }

    public static TheoryData<string> Services
    {
        get
        {
            var data = new TheoryData<string>();

            foreach (var slice in ServiceArchitecture.Slices)
            {
                data.Add(slice.Name);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(ServicePairs))]
    public void Services_do_not_reach_into_each_others_internals(string from, string to)
    {
        var a = ServiceArchitecture.Slices.Single(s => s.Name == from);
        var b = ServiceArchitecture.Slices.Single(s => s.Name == to);

        MicroserviceRules
            .ServiceMustNotTouchAnotherServicesInternals(a, b)
            .Check(ServiceArchitecture.Services);
    }

    [Theory]
    [MemberData(nameof(Services))]
    public void Published_contracts_do_not_leak_internals(string service)
    {
        var slice = ServiceArchitecture.Slices.Single(s => s.Name == service);

        MicroserviceRules
            .ContractsMustNotLeakInternals(slice)
            .Check(ServiceArchitecture.Services);
    }

    [Fact]
    public void No_shared_library_couples_services_together()
    {
        MicroserviceRules
            .NoSharedKitchenSinkLibrary("Acme")
            .Check(ServiceArchitecture.Services);
    }
}
