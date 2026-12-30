using Violations.Shipping.Infrastructure;

namespace Violations.Shipping.Application;

// VIOLATION (L3): the application layer reaches into infrastructure.
public sealed class ShipmentService
{
    private readonly ShipmentWriter _writer = new();

    public void Save() => _writer.Write();
}
