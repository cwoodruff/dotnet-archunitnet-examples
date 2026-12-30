using Acme.Ordering.Application;
using Acme.Ordering.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

namespace Acme.Ordering.Api;

/// <summary>
/// Composition root.
/// <para>
/// Deliberately an explicit class in the <c>Acme.Ordering.Api</c> namespace
/// rather than top-level statements. Top-level statements compile into the
/// <i>global</i> namespace, which would place the composition root outside every
/// namespace-scoped architecture rule — the one file most worth governing would
/// be the one file nothing checked.
/// </para>
/// </summary>
public static class Program
{
    public static void Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.Services.AddOrderingApplication();

        // Note: no AddDbContext here. Persistence registration lives in
        // Infrastructure, because the architecture rules forbid the Api layer
        // from referencing EF Core at all.
        builder.Services.AddOrderingInfrastructure("ordering");

        builder.Services.AddHealthChecks();
        builder.Services.AddProblemDetails();
        builder.Services.AddOpenApi();

        var app = builder.Build();

        app.UseExceptionHandler();
        app.UseStatusCodePages();

        app.MapOpenApi();
        app.MapHealthChecks("/health", new HealthCheckOptions());
        app.MapOrderingEndpoints();

        app.Run();
    }
}
