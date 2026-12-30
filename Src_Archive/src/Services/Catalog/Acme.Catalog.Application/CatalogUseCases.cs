using Acme.Catalog.Contracts;
using Acme.Catalog.Domain;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Acme.Catalog.Application;

/// <summary>Marker used to locate this assembly.</summary>
public sealed class ApplicationAssemblyMarker;

/// <summary>
/// Outbound port. Implemented in Infrastructure, so the use cases never learn
/// where messages actually go.
/// </summary>
public interface IIntegrationEventPublisher
{
    Task PublishAsync(object integrationEvent, CancellationToken cancellationToken);
}

public enum CatalogOperation
{
    Succeeded,
    NotFound,
    Conflict,
}

public sealed record CatalogResult(
    CatalogOperation Operation,
    CatalogItemResponse? Item = null,
    string? Problem = null)
{
    public static CatalogResult Ok(CatalogItemResponse item) =>
        new(CatalogOperation.Succeeded, item);

    public static CatalogResult NotFound() => new(CatalogOperation.NotFound);

    public static CatalogResult Conflict(string problem) =>
        new(CatalogOperation.Conflict, Problem: problem);
}

internal static class CatalogMapper
{
    public static CatalogItemResponse ToResponse(CatalogItem item) => new(
        item.Id.Value,
        item.Sku,
        item.Name,
        item.PriceAmount,
        item.Currency,
        item.StockOnHand,
        item.IsAvailable,
        item.IsDiscontinued,
        item.AddedAt);
}

public sealed class AddCatalogItemHandler(
    ICatalogItemRepository repository,
    IIntegrationEventPublisher publisher,
    TimeProvider timeProvider,
    ILogger<AddCatalogItemHandler> logger)
{
    public async Task<CatalogResult> HandleAsync(
        AddCatalogItemRequest request,
        CancellationToken cancellationToken)
    {
        var existing = await repository.FindBySkuAsync(request.Sku, cancellationToken);

        if (existing is not null)
        {
            return CatalogResult.Conflict($"SKU '{request.Sku}' already exists.");
        }

        var item = CatalogItem.Add(
            request.Sku,
            request.Name,
            request.Price,
            request.Currency,
            request.InitialStock,
            timeProvider.GetUtcNow());

        await repository.AddAsync(item, cancellationToken);
        await repository.SaveChangesAsync(cancellationToken);

        await publisher.PublishAsync(
            new CatalogItemAddedIntegrationEvent(
                item.Id.Value,
                item.Sku,
                item.Name,
                item.PriceAmount,
                item.Currency,
                timeProvider.GetUtcNow()),
            cancellationToken);

        logger.LogInformation("Added catalog item {Sku} ({ItemId})", item.Sku, item.Id.Value);

        return CatalogResult.Ok(CatalogMapper.ToResponse(item));
    }
}

public sealed class GetCatalogItemHandler(ICatalogItemRepository repository)
{
    public async Task<CatalogResult> HandleAsync(Guid id, CancellationToken cancellationToken)
    {
        var item = await repository.FindAsync(new CatalogItemId(id), cancellationToken);

        return item is null
            ? CatalogResult.NotFound()
            : CatalogResult.Ok(CatalogMapper.ToResponse(item));
    }
}

public sealed class ListCatalogItemsHandler(ICatalogItemRepository repository)
{
    public async Task<IReadOnlyList<CatalogItemResponse>> HandleAsync(
        bool availableOnly,
        CancellationToken cancellationToken)
    {
        var items = await repository.ListAsync(availableOnly, cancellationToken);

        return [.. items.Select(CatalogMapper.ToResponse)];
    }
}

public sealed class RepriceCatalogItemHandler(
    ICatalogItemRepository repository,
    IIntegrationEventPublisher publisher,
    TimeProvider timeProvider,
    ILogger<RepriceCatalogItemHandler> logger)
{
    public async Task<CatalogResult> HandleAsync(
        Guid id,
        RepriceRequest request,
        CancellationToken cancellationToken)
    {
        var item = await repository.FindAsync(new CatalogItemId(id), cancellationToken);

        if (item is null)
        {
            return CatalogResult.NotFound();
        }

        var oldPrice = item.PriceAmount;

        try
        {
            item.Reprice(request.Price);
        }
        catch (Exception ex) when (ex is CatalogItemDiscontinuedException or ArgumentOutOfRangeException)
        {
            return CatalogResult.Conflict(ex.Message);
        }

        await repository.SaveChangesAsync(cancellationToken);

        await publisher.PublishAsync(
            new CatalogItemRepricedIntegrationEvent(
                item.Id.Value,
                item.Sku,
                oldPrice,
                item.PriceAmount,
                item.Currency,
                timeProvider.GetUtcNow()),
            cancellationToken);

        logger.LogInformation(
            "Repriced {Sku} from {OldPrice} to {NewPrice}", item.Sku, oldPrice, item.PriceAmount);

        return CatalogResult.Ok(CatalogMapper.ToResponse(item));
    }
}

public sealed class AdjustStockHandler(
    ICatalogItemRepository repository,
    IIntegrationEventPublisher publisher,
    TimeProvider timeProvider,
    ILogger<AdjustStockHandler> logger)
{
    public async Task<CatalogResult> HandleAsync(
        Guid id,
        AdjustStockRequest request,
        CancellationToken cancellationToken)
    {
        var item = await repository.FindAsync(new CatalogItemId(id), cancellationToken);

        if (item is null)
        {
            return CatalogResult.NotFound();
        }

        try
        {
            item.AdjustStock(request.Delta);
        }
        catch (Exception ex) when (ex is InsufficientStockException or CatalogItemDiscontinuedException)
        {
            return CatalogResult.Conflict(ex.Message);
        }

        await repository.SaveChangesAsync(cancellationToken);

        if (item.StockOnHand == 0)
        {
            await publisher.PublishAsync(
                new CatalogItemOutOfStockIntegrationEvent(
                    item.Id.Value, item.Sku, timeProvider.GetUtcNow()),
                cancellationToken);

            logger.LogWarning("{Sku} is now out of stock", item.Sku);
        }

        return CatalogResult.Ok(CatalogMapper.ToResponse(item));
    }
}

/// <summary>
/// Registration beside the use cases. References DI abstractions only — never
/// the web host — so Application stays callable from a queue consumer or a test.
/// </summary>
public static class CatalogApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddCatalogApplication(this IServiceCollection services)
    {
        services.AddScoped<AddCatalogItemHandler>();
        services.AddScoped<GetCatalogItemHandler>();
        services.AddScoped<ListCatalogItemsHandler>();
        services.AddScoped<RepriceCatalogItemHandler>();
        services.AddScoped<AdjustStockHandler>();

        if (!services.Any(d => d.ServiceType == typeof(TimeProvider)))
        {
            services.AddSingleton(TimeProvider.System);
        }

        return services;
    }
}
