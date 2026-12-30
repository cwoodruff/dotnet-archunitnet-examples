using Acme.Ordering.Contracts;
using Acme.Ordering.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Acme.Ordering.Application;

/// <summary>Marker used to locate this assembly.</summary>
public sealed class ApplicationAssemblyMarker;

/// <summary>
/// Outbound port. Implemented in Infrastructure, so the use cases never learn
/// whether messages go to Service Bus, a log, or nowhere at all.
/// </summary>
public interface IIntegrationEventPublisher
{
    Task PublishAsync(object integrationEvent, CancellationToken cancellationToken);
}

/// <summary>Outcome of a use case, so handlers never throw for expected paths.</summary>
public enum OrderOperation
{
    Succeeded,
    NotFound,
    Conflict,
}

public sealed record OrderResult(
    OrderOperation Operation,
    OrderResponse? Order = null,
    string? Problem = null)
{
    public static OrderResult Ok(OrderResponse order) => new(OrderOperation.Succeeded, order);

    public static OrderResult NotFound() => new(OrderOperation.NotFound);

    public static OrderResult Conflict(string problem) =>
        new(OrderOperation.Conflict, Problem: problem);
}

/// <summary>Maps the aggregate onto the wire contract. Kept in one place so the
/// shape of the API cannot drift per endpoint.</summary>
internal static class OrderMapper
{
    public static OrderResponse ToResponse(Order order)
    {
        var total = order.Total();

        return new OrderResponse(
            order.Id.Value,
            order.Reference,
            order.Status.ToString(),
            order.Currency,
            total.Amount,
            order.PlacedAt,
            [.. order.Lines.Select(l => new OrderLineResponse(
                l.Sku,
                l.Quantity,
                l.UnitPriceAmount,
                l.LineTotal().Amount))]);
    }
}

public sealed class PlaceOrderHandler(
    IOrderRepository repository,
    IIntegrationEventPublisher publisher,
    TimeProvider timeProvider,
    ILogger<PlaceOrderHandler> logger)
{
    public async Task<OrderResult> HandleAsync(
        PlaceOrderRequest request,
        CancellationToken cancellationToken)
    {
        if (request.Lines.Count == 0)
        {
            return OrderResult.Conflict("An order must contain at least one line.");
        }

        var order = Order.Place(request.Reference, request.Currency, timeProvider.GetUtcNow());

        foreach (var line in request.Lines)
        {
            order.AddLine(line.Sku, line.Quantity, line.UnitPrice);
        }

        await repository.AddAsync(order, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        var total = order.Total();

        await publisher.PublishAsync(
            new OrderPlacedIntegrationEvent(
                order.Id.Value,
                order.Reference,
                total.Amount,
                total.Currency,
                timeProvider.GetUtcNow()),
            cancellationToken);

        logger.LogInformation(
            "Placed order {OrderId} ({Reference}) for {Total} {Currency}",
            order.Id.Value, order.Reference, total.Amount, total.Currency);

        return OrderResult.Ok(OrderMapper.ToResponse(order));
    }
}

public sealed class GetOrderHandler(IOrderRepository repository)
{
    public async Task<OrderResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await repository.FindAsync(new OrderId(id), cancellationToken);

        return order is null
            ? OrderResult.NotFound()
            : OrderResult.Ok(OrderMapper.ToResponse(order));
    }
}

public sealed class ListOrdersHandler(IOrderRepository repository)
{
    public async Task<IReadOnlyList<OrderResponse>> HandleAsync(
        string? status,
        CancellationToken cancellationToken)
    {
        OrderStatus? parsed = Enum.TryParse<OrderStatus>(status, ignoreCase: true, out var value)
            ? value
            : null;

        var orders = await repository.ListAsync(parsed, cancellationToken);

        return [.. orders.Select(OrderMapper.ToResponse)];
    }
}

public sealed class ConfirmOrderHandler(
    IOrderRepository repository,
    IIntegrationEventPublisher publisher,
    TimeProvider timeProvider,
    ILogger<ConfirmOrderHandler> logger)
{
    public async Task<OrderResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await repository.FindAsync(new OrderId(id), cancellationToken);

        if (order is null)
        {
            return OrderResult.NotFound();
        }

        try
        {
            order.Confirm();
        }
        catch (Exception ex) when (ex is OrderNotModifiableException or EmptyOrderException)
        {
            return OrderResult.Conflict(ex.Message);
        }

        await repository.SaveChangesAsync(cancellationToken);

        var total = order.Total();

        await publisher.PublishAsync(
            new OrderConfirmedIntegrationEvent(
                order.Id.Value,
                order.Reference,
                total.Amount,
                total.Currency,
                timeProvider.GetUtcNow()),
            cancellationToken);

        logger.LogInformation("Confirmed order {OrderId}", order.Id.Value);

        return OrderResult.Ok(OrderMapper.ToResponse(order));
    }
}

public sealed class CancelOrderHandler(
    IOrderRepository repository,
    IIntegrationEventPublisher publisher,
    TimeProvider timeProvider,
    ILogger<CancelOrderHandler> logger)
{
    public async Task<OrderResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var order = await repository.FindAsync(new OrderId(id), cancellationToken);

        if (order is null)
        {
            return OrderResult.NotFound();
        }

        try
        {
            order.Cancel();
        }
        catch (OrderNotModifiableException ex)
        {
            return OrderResult.Conflict(ex.Message);
        }

        await repository.SaveChangesAsync(cancellationToken);

        await publisher.PublishAsync(
            new OrderCancelledIntegrationEvent(
                order.Id.Value, order.Reference, timeProvider.GetUtcNow()),
            cancellationToken);

        logger.LogInformation("Cancelled order {OrderId}", order.Id.Value);

        return OrderResult.Ok(OrderMapper.ToResponse(order));
    }
}

/// <summary>
/// Registration lives beside the use cases it registers. Note this extension
/// references only DI abstractions — never the web host — so the Application
/// layer stays callable from a queue consumer or a test.
/// </summary>
public static class OrderingApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddOrderingApplication(this IServiceCollection services)
    {
        services.AddScoped<PlaceOrderHandler>();
        services.AddScoped<GetOrderHandler>();
        services.AddScoped<ListOrdersHandler>();
        services.AddScoped<ConfirmOrderHandler>();
        services.AddScoped<CancelOrderHandler>();

        services.TryAddSingletonTimeProvider();

        return services;
    }

    private static void TryAddSingletonTimeProvider(this IServiceCollection services)
    {
        if (services.Any(d => d.ServiceType == typeof(TimeProvider)))
        {
            return;
        }

        services.AddSingleton(TimeProvider.System);
    }
}
