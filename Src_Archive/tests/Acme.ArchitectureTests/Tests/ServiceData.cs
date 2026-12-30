using Acme.ArchitectureTests.Architecture;

namespace Acme.ArchitectureTests.Tests;

/// <summary>
/// Shared xUnit theory data so every per-service rule automatically covers
/// every service. Adding a service to <see cref="ServiceArchitecture.Slices"/>
/// expands the whole suite with no other edit.
/// </summary>
public static class ServiceData
{
    public static TheoryData<string> All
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

    public static ServiceSlice Slice(string name) =>
        ServiceArchitecture.Slices.Single(s => s.Name == name);
}
