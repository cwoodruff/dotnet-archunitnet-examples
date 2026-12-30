namespace Acme.Catalog.Contracts;

/// <summary>Marker used to locate this assembly.</summary>
public sealed class ContractsAssemblyMarker;

// =============================================================================
// Wire contract. The ONLY part of Catalog another service may reference, so
// nothing here may mention a domain type.
// =============================================================================

public sealed record AddCatalogItemRequest(
    string Sku,
    string Name,
    decimal Price,
    string Currency,
    int InitialStock);

public sealed record RepriceRequest(decimal Price);

public sealed record AdjustStockRequest(int Delta);

public sealed record CatalogItemResponse(
    Guid Id,
    string Sku,
    string Name,
    decimal Price,
    string Currency,
    int StockOnHand,
    bool IsAvailable,
    bool IsDiscontinued,
    DateTimeOffset AddedAt);

// =============================================================================
// Integration events. Immutable and free of domain types.
// =============================================================================

public sealed record CatalogItemAddedIntegrationEvent(
    Guid CatalogItemId,
    string Sku,
    string Name,
    decimal Price,
    string Currency,
    DateTimeOffset OccurredAt);

public sealed record CatalogItemRepricedIntegrationEvent(
    Guid CatalogItemId,
    string Sku,
    decimal OldPrice,
    decimal NewPrice,
    string Currency,
    DateTimeOffset OccurredAt);

public sealed record CatalogItemOutOfStockIntegrationEvent(
    Guid CatalogItemId,
    string Sku,
    DateTimeOffset OccurredAt);
