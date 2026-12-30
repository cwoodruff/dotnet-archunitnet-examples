namespace Acme.Ordering.Domain;

/// <summary>Marker used to locate this assembly. Never referenced by tests.</summary>
public sealed class DomainAssemblyMarker;

/// <summary>Strongly typed identity, so an order id cannot be passed where some
/// other id is expected.</summary>
public readonly record struct OrderId(Guid Value)
{
    public static OrderId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

/// <summary>Money is a value object: amount and currency travel together.</summary>
public sealed record Money(decimal Amount, string Currency)
{
    public static Money Zero(string currency) => new(0m, currency);

    public Money Add(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Cannot add {other.Currency} to {Currency}.");
        }

        return this with { Amount = Amount + other.Amount };
    }

    public Money Multiply(int factor) => this with { Amount = Amount * factor };
}

public enum OrderStatus
{
    Placed = 0,
    Confirmed = 1,
    Cancelled = 2,
}

/// <summary>
/// Aggregate root. All mutation goes through behaviour rather than public
/// setters, so the invariants cannot be bypassed by a handler or a mapper.
/// </summary>
public sealed class Order
{
    private readonly List<OrderLine> _lines = [];

    // Required for EF Core materialisation. Not for application use.
    private Order()
    {
        Reference = string.Empty;
        Currency = "USD";
    }

    private Order(OrderId id, string reference, string currency, DateTimeOffset placedAt)
    {
        Id = id;
        Reference = reference;
        Currency = currency;
        PlacedAt = placedAt;
        Status = OrderStatus.Placed;
    }

    public OrderId Id { get; private set; }

    public string Reference { get; private set; }

    public string Currency { get; private set; }

    public DateTimeOffset PlacedAt { get; private set; }

    public OrderStatus Status { get; private set; }

    public IReadOnlyList<OrderLine> Lines => _lines;

    public static Order Place(string reference, string currency, DateTimeOffset placedAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reference);
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);

        return new Order(OrderId.New(), reference.Trim(), currency.ToUpperInvariant(), placedAt);
    }

    public void AddLine(string sku, int quantity, decimal unitPrice)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sku);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quantity);
        ArgumentOutOfRangeException.ThrowIfNegative(unitPrice);

        if (Status is not OrderStatus.Placed)
        {
            throw new OrderNotModifiableException(Id, Status);
        }

        var existing = _lines.FirstOrDefault(
            l => string.Equals(l.Sku, sku, StringComparison.OrdinalIgnoreCase));

        if (existing is not null)
        {
            existing.IncreaseQuantity(quantity);
            return;
        }

        _lines.Add(new OrderLine(sku.Trim(), quantity, unitPrice, Currency));
    }

    public void Confirm()
    {
        if (Status is OrderStatus.Confirmed)
        {
            return;
        }

        if (Status is not OrderStatus.Placed)
        {
            throw new OrderNotModifiableException(Id, Status);
        }

        if (_lines.Count == 0)
        {
            throw new EmptyOrderException(Id);
        }

        Status = OrderStatus.Confirmed;
    }

    public void Cancel()
    {
        if (Status is OrderStatus.Cancelled)
        {
            return;
        }

        if (Status is OrderStatus.Confirmed)
        {
            throw new OrderNotModifiableException(Id, Status);
        }

        Status = OrderStatus.Cancelled;
    }

    public Money Total() =>
        _lines.Aggregate(Money.Zero(Currency), (running, line) => running.Add(line.LineTotal()));
}

/// <summary>
/// Owned by <see cref="Order"/>. Price is stored flat so the aggregate maps to
/// any provider without nested owned types, while callers still work in
/// <see cref="Money"/>.
/// </summary>
public sealed class OrderLine
{
    private OrderLine()
    {
        Sku = string.Empty;
        Currency = "USD";
    }

    internal OrderLine(string sku, int quantity, decimal unitPrice, string currency)
    {
        Sku = sku;
        Quantity = quantity;
        UnitPriceAmount = unitPrice;
        Currency = currency;
    }

    public string Sku { get; private set; }

    public int Quantity { get; private set; }

    public decimal UnitPriceAmount { get; private set; }

    public string Currency { get; private set; }

    public Money UnitPrice() => new(UnitPriceAmount, Currency);

    public Money LineTotal() => UnitPrice().Multiply(Quantity);

    internal void IncreaseQuantity(int by)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(by);
        Quantity += by;
    }
}

public sealed class OrderNotFoundException(OrderId id)
    : Exception($"Order '{id}' was not found.")
{
    public OrderId OrderId { get; } = id;
}

public sealed class OrderNotModifiableException(OrderId id, OrderStatus status)
    : Exception($"Order '{id}' cannot be modified while it is {status}.")
{
    public OrderId OrderId { get; } = id;

    public OrderStatus Status { get; } = status;
}

public sealed class EmptyOrderException(OrderId id)
    : Exception($"Order '{id}' has no lines and cannot be confirmed.")
{
    public OrderId OrderId { get; } = id;
}

/// <summary>
/// Persistence abstraction declared by the domain and implemented in
/// Infrastructure, so the dependency points inward.
/// </summary>
public interface IOrderRepository
{
    Task<Order?> FindAsync(OrderId id, CancellationToken cancellationToken);

    Task<IReadOnlyList<Order>> ListAsync(OrderStatus? status, CancellationToken cancellationToken);

    Task AddAsync(Order order, CancellationToken cancellationToken);

    Task SaveChangesAsync(CancellationToken cancellationToken);
}
