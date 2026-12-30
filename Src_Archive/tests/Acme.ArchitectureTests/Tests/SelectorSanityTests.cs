using Acme.ArchitectureTests.Architecture;
using static ArchUnitNET.Fluent.ArchRuleDefinition;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// Guards against the quiet failure mode of architecture testing: a rule whose
/// selector matches nothing passes, and keeps passing forever.
/// <para>
/// If someone renames a namespace, moves to a different layout, or the loader
/// silently finds no assemblies, every rule above would go green while checking
/// precisely nothing. These tests make that impossible.
/// </para>
/// </summary>
[Trait("Category", "Architecture")]
[Trait("Tier", "Blocking")]
public sealed class SelectorSanityTests
{
    public static TheoryData<string> Services => ServiceData.All;

    [Fact]
    public void Architecture_actually_loaded_some_assemblies()
    {
        var assemblies = ServiceArchitecture.Services.Assemblies.ToList();

        Assert.True(
            assemblies.Count >= ServiceArchitecture.Slices.Length,
            $"Expected at least {ServiceArchitecture.Slices.Length} assemblies, " +
            $"found {assemblies.Count}. The loader is not finding the build output.");
    }

    [Theory]
    [MemberData(nameof(Services))]
    public void Every_expected_layer_of_every_service_contains_types(string service)
    {
        var slice = ServiceData.Slice(service);
        var missing = new List<string>();

        foreach (var layer in new[] { "Domain", "Application", "Infrastructure", "Api", "Contracts" })
        {
            var count = Types()
                .That().ResideInNamespaceMatching(slice.Layer(layer))
                .GetObjects(ServiceArchitecture.Services)
                .Count();

            if (count == 0)
            {
                missing.Add($"{slice.Root}.{layer}");
            }
        }

        Assert.True(
            missing.Count == 0,
            "These layers matched zero types, so any rule targeting them passes " +
            "vacuously: " + string.Join(", ", missing));
    }

    [Fact]
    public void Violation_fixture_is_excluded_from_the_production_architecture()
    {
        var leaked = Types()
            .That().ResideInNamespaceMatching(@"^Violations(?:\..*)?$")
            .GetObjects(ServiceArchitecture.Services)
            .ToList();

        Assert.True(
            leaked.Count == 0,
            "The deliberately broken fixture leaked into the production " +
            "architecture; every rule below would fail for the wrong reason.");
    }
}
