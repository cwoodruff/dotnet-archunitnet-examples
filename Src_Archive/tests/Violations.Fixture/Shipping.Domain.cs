using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Violations.Billing.Domain;

namespace Violations.Shipping.Domain;

// VIOLATION (D1 / L2): a DbContext declared in the domain layer.
public sealed class ShipmentDbContext(DbContextOptions<ShipmentDbContext> options)
    : DbContext(options);

public sealed class Shipment
{
    public Guid Id { get; set; }

    // VIOLATION (A1): reaches into another service's private domain layer.
    public Invoice? Invoice { get; set; }

    // VIOLATION (N1): public Task-returning method without the Async suffix.
    public async Task Dispatch()
    {
        await Task.Delay(1);

        // VIOLATION (N2): writes to the console instead of ILogger.
        Console.WriteLine("dispatched");
    }

    // VIOLATION (S1): broken hashing algorithm.
    public static byte[] WeakHash(string value) =>
        MD5.HashData(Encoding.UTF8.GetBytes(value));

    // VIOLATION (N3): constructs HttpClient directly.
    public static HttpClient BuildClient() => new();
}

// VIOLATION (C1): an integration event outside the Contracts layer.
public sealed class ShipmentDispatchedIntegrationEvent
{
    public Guid ShipmentId { get; set; }
}
