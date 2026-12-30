using Acme.Catalog.Application;
using Acme.Catalog.Infrastructure;

namespace Acme.Catalog.Api;

/// <summary>
/// Composition root.
/// <para>
/// An explicit class in the <c>Acme.Catalog.Api</c> namespace rather than
/// top-level statements: top-level statements compile into the <i>global</i>
/// namespace, which would place the composition root outside every
/// namespace-scoped architecture rule.
/// </para>
/// </summary>
public static class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddCatalogApplication();

        // No AddDbContext here: persistence registration belongs to
        // Infrastructure, because the Api layer may not reference EF Core.
        builder.Services.AddCatalogInfrastructure("catalog");

        builder.Services.AddHealthChecks();
        builder.Services.AddProblemDetails();
        builder.Services.AddOpenApi();

        var app = builder.Build();

        app.UseExceptionHandler();
        app.UseStatusCodePages();

        app.MapOpenApi();
        app.MapHealthChecks("/health");
        app.MapCatalogEndpoints();

        await app.Services.SeedCatalogAsync(TimeProvider.System);

        await app.RunAsync();
    }
}
