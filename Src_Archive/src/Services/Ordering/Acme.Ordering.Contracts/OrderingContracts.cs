namespace Acme.Ordering.Contracts;

/// <summary>Marker used to locate this assembly.</summary>
public sealed class ContractsAssemblyMarker;

// =============================================================================
// Wire contract. This assembly is the ONLY part of Ordering another service may
// reference, so nothing here may mention a domain type.
// =============================================================================

public sealed record PlaceOrderRequest(
    string Reference,
    string Currency,
    IReadOnlyList<OrderLineRequest> Lines);

public sealed record OrderLineRequest(string Sku, int Quantity, decimal UnitPrice);

public sealed record OrderLineResponse(
    string Sku,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public sealed record OrderResponse(
    Guid Id,
    string Reference,
    string Status,
    string Currency,
    decimal Total,
    DateTimeOffset PlacedAt,
    IReadOnlyList<OrderLineResponse> Lines);

// =============================================================================
// Integration events. Immutable by construction, and free of domain types, so a
// consumer can deserialise them without taking a dependency on Ordering.
// =============================================================================

public sealed record OrderPlacedIntegrationEvent(
    Guid OrderId,
    string Reference,
    decimal Total,
    string Currency,
    DateTimeOffset OccurredAt);

public sealed record OrderConfirmedIntegrationEvent(
    Guid OrderId,
    string Reference,
    decimal Total,
    string Currency,
    DateTimeOffset OccurredAt);

public sealed record OrderCancelledIntegrationEvent(
    Guid OrderId,
    string Reference,
    DateTimeOffset OccurredAt);
