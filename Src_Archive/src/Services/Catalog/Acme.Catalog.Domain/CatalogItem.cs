namespace Acme.Catalog.Domain;

/// <summary>Marker used to locate this assembly. Never referenced by tests.</summary>
public sealed class DomainAssemblyMarker;

public readonly record struct CatalogItemId(Guid Value)
{
    public static CatalogItemId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public sealed record Money(decimal Amount, string Currency)
{
    public Money WithAmount(decimal amount)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(amount);
        return this with { Amount = amount };
    }
}

/// <summary>
/// Aggregate root for a sellable item. Stock and price changes are behaviour,
/// not setters, so "price went negative" cannot happen through a mapper.
/// </summary>
public sealed class CatalogItem
{
    private CatalogItem()
    {
        Sku = string.Empty;
        Name = string.Empty;
        Currency = "USD";
    }

    private CatalogItem(
        CatalogItemId id,
        string sku,
        string name,
        decimal price,
        string currency,
        int stock,
        DateTimeOffset addedAt)
    {
        Id = id;
        Sku = sku;
        Name = name;
        PriceAmount = price;
        Currency = currency;
        StockOnHand = stock;
        AddedAt = addedAt;
        IsDiscontinued = false;
    }

    public CatalogItemId Id { get; private set; }

    public string Sku { get; private set; }

    public string Name { get; private set; }

    public decimal PriceAmount { get; private set; }

    public string Currency { get; private set; }

    public int StockOnHand { get; private set; }

    public bool IsDiscontinued { get; private set; }

    public DateTimeOffset AddedAt { get; private set; }

    public Money Price() => new(PriceAmount, Currency);

    public bool IsAvailable => !IsDiscontinued && StockOnHand > 0;

    public static CatalogItem Add(
        string sku,
        string name,
        decimal price,
        string currency,
        int initialStock,
        DateTimeOffset addedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        ArgumentOutOfRangeException.ThrowIfNegative(price);
        ArgumentOutOfRangeException.ThrowIfNegative(initialStock);

        return new CatalogItem(
            CatalogItemId.New(),
            sku.Trim().ToUpperInvariant(),
            name.Trim(),
            price,
            currency.ToUpperInvariant(),
            initialStock,
            addedAt);
    }

    public void Reprice(decimal newPrice)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(newPrice);

        if (IsDiscontinued)
        {
            throw new CatalogItemDiscontinuedException(Id);
        }

        PriceAmount = newPrice;
    }

    public void AdjustStock(int delta)
    {
        if (IsDiscontinued)
        {
            throw new CatalogItemDiscontinuedException(Id);
        }

        var updated = StockOnHand + delta;

        if (updated < 0)
        {
            throw new InsufficientStockException(Id, StockOnHand, delta);
        }

        StockOnHand = updated;
    }

    public void Discontinue() => IsDiscontinued = true;
}

public sealed class CatalogItemNotFoundException(CatalogItemId id)
    : Exception($"Catalog item '{id}' was not found.")
{
    public CatalogItemId CatalogItemId { get; } = id;
}

public sealed class CatalogItemDiscontinuedException(CatalogItemId id)
    : Exception($"Catalog item '{id}' is discontinued and cannot be changed.")
{
    public CatalogItemId CatalogItemId { get; } = id;
}

public sealed class InsufficientStockException(CatalogItemId id, int onHand, int delta)
    : Exception($"Catalog item '{id}' has {onHand} on hand; cannot apply {delta}.")
{
    public CatalogItemId CatalogItemId { get; } = id;

    public int OnHand { get; } = onHand;

    public int Delta { get; } = delta;
}

public sealed class DuplicateSkuException(string sku)
    : Exception($"A catalog item with SKU '{sku}' already exists.")
{
    public string Sku { get; } = sku;
}

public interface ICatalogItemRepository
{
    Task<CatalogItem?> FindAsync(CatalogItemId id, CancellationToken cancellationToken);

    Task<CatalogItem?> FindBySkuAsync(string sku, CancellationToken cancellationToken);

    Task<IReadOnlyList<CatalogItem>> ListAsync(
        bool availableOnly,
        CancellationToken cancellationToken);

    Task AddAsync(CatalogItem item, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
