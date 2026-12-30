using System.Collections.Immutable;
using ArchUnitNET.Loader;

namespace Acme.ArchitectureTests.Architecture;

/// <summary>
/// Discovers and loads service assemblies at run time.
/// <para>
/// This type is the reason the test project needs no compile-time reference to
/// any service. Assemblies are located on disk in the build output and read by
/// ArchUnitNET directly, so adding a new service to the solution brings it under
/// test automatically — no edit to this project required.
/// </para>
/// </summary>
public static class ServiceArchitecture
{
    private const string CompanyPrefix = "Acme";

    private static readonly Lazy<ArchUnitNET.Domain.Architecture> LazyServices =
        new(() => Load(CompanyPrefix), LazyThreadSafetyMode.ExecutionAndPublication);

    private static readonly Lazy<ArchUnitNET.Domain.Architecture> LazyViolations =
        new(() => Load("Violations"), LazyThreadSafetyMode.ExecutionAndPublication);

    /// <summary>
    /// Every production service assembly, loaded once for the whole test run.
    /// Loading is the expensive step; rule evaluation afterwards is cheap.
    /// </summary>
    public static ArchUnitNET.Domain.Architecture Services => LazyServices.Value;

    /// <summary>
    /// The deliberately broken fixture, used only to prove that the rules
    /// actually detect violations. See <c>RuleEffectivenessTests</c>.
    /// </summary>
    public static ArchUnitNET.Domain.Architecture Violations => LazyViolations.Value;

    /// <summary>The services this suite knows about, derived from what was loaded.</summary>
    public static ImmutableArray<ServiceSlice> Slices { get; } =
    [
        new(CompanyPrefix, "Ordering"),
        new(CompanyPrefix, "Catalog"),
    ];

    /// <summary>Every ordered pair of distinct services, for cross-service rules.</summary>
    public static IEnumerable<(ServiceSlice From, ServiceSlice To)> SlicePairs =>
        from a in Slices
        from b in Slices
        where !a.Equals(b)
        select (a, b);

    private static ArchUnitNET.Domain.Architecture Load(string prefix)
    {
        var binRoot = LocateArtifactsBin();
        var loader = new ArchLoader();
        var loaded = 0;

        foreach (var projectDir in Directory.EnumerateDirectories(binRoot))
        {
            var projectName = Path.GetFileName(projectDir);

            if (!projectName.StartsWith(prefix + ".", StringComparison.Ordinal))
            {
                continue;
            }

            // Never analyse the test assemblies themselves.
            if (projectName.EndsWith(".ArchitectureTests", StringComparison.Ordinal))
            {
                continue;
            }

            // Each project's own output folder contains its own assembly plus
            // copies of its dependencies. Load only the assembly the folder is
            // named after, so nothing is loaded twice.
            var assembly = Directory
                .EnumerateFiles(projectDir, projectName + ".dll", SearchOption.AllDirectories)
                .FirstOrDefault();

            if (assembly is null)
            {
                continue;
            }

            loader.LoadFilteredDirectory(
                Path.GetDirectoryName(assembly)!,
                Path.GetFileName(assembly));

            loaded++;
        }

        if (loaded == 0)
        {
            throw new InvalidOperationException(
                $"No assemblies matching '{prefix}.*' were found under '{binRoot}'. " +
                "Build the solution before running architecture tests.");
        }

        return loader.Build();
    }

    /// <summary>
    /// Walks up from the test assembly looking for the shared artifacts output
    /// directory configured in Directory.Build.props.
    /// </summary>
    private static string LocateArtifactsBin()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);

        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "artifacts", "bin");

            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException(
            "Could not locate 'artifacts/bin'. These tests expect " +
            "<UseArtifactsOutput>true</UseArtifactsOutput> in Directory.Build.props.");
    }
}
