using Acme.Catalog.Application;
using Acme.Catalog.Contracts;

namespace Acme.Catalog.Api;

/// <summary>
/// Transport adapter. Translates HTTP to use cases and results back to status
/// codes. No business rules here, and no domain type crosses the wire.
/// </summary>
public static class CatalogEndpoints
{
    public static IEndpointRouteBuilder MapCatalogEndpoints(this IEndpointRouteBuilder app)
    {
        var items = app.MapGroup("/catalog/items").WithTags("Catalog");

        items.MapPost("/", AddAsync)
            .WithName("AddCatalogItem")
            .WithSummary("Add a new item to the catalog.");

        items.MapGet("/", ListAsync)
            .WithName("ListCatalogItems")
            .WithSummary("List catalog items, optionally only those available.");

        items.MapGet("/{id:guid}", GetAsync)
            .WithName("GetCatalogItem")
            .WithSummary("Fetch a single catalog item.");

        items.MapPost("/{id:guid}/reprice", RepriceAsync)
            .WithName("RepriceCatalogItem")
            .WithSummary("Change an item's price.");

        items.MapPost("/{id:guid}/stock", AdjustStockAsync)
            .WithName("AdjustCatalogItemStock")
            .WithSummary("Apply a positive or negative stock adjustment.");

        return app;
    }

    private static async Task<IResult> AddAsync(
        AddCatalogItemRequest request,
        AddCatalogItemHandler handler,
        CancellationToken cancellationToken)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Sku))
        {
            errors["sku"] = ["A SKU is required."];
        }

        if (string.IsNullOrWhiteSpace(request.Name))
        {
            errors["name"] = ["A name is required."];
        }

        if (request.Price < 0)
        {
            errors["price"] = ["Price cannot be negative."];
        }

        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var result = await handler.HandleAsync(request, cancellationToken);

        return result.Operation switch
        {
            CatalogOperation.Succeeded => Results.Created(
                $"/catalog/items/{result.Item!.Id}", result.Item),
            CatalogOperation.Conflict => Results.Problem(
                detail: result.Problem, statusCode: StatusCodes.Status409Conflict),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
        };
    }

    private static async Task<IResult> ListAsync(
        ListCatalogItemsHandler handler,
        CancellationToken cancellationToken,
        bool availableOnly = false) =>
        Results.Ok(await handler.HandleAsync(availableOnly, cancellationToken));

    private static async Task<IResult> GetAsync(
        Guid id,
        GetCatalogItemHandler handler,
        CancellationToken cancellationToken) =>
        Translate(await handler.HandleAsync(id, cancellationToken));

    private static async Task<IResult> RepriceAsync(
        Guid id,
        RepriceRequest request,
        RepriceCatalogItemHandler handler,
        CancellationToken cancellationToken) =>
        Translate(await handler.HandleAsync(id, request, cancellationToken));

    private static async Task<IResult> AdjustStockAsync(
        Guid id,
        AdjustStockRequest request,
        AdjustStockHandler handler,
        CancellationToken cancellationToken) =>
        Translate(await handler.HandleAsync(id, request, cancellationToken));

    private static IResult Translate(CatalogResult result) => result.Operation switch
    {
        CatalogOperation.Succeeded => Results.Ok(result.Item),
        CatalogOperation.NotFound => Results.Problem(
            detail: "Catalog item not found.", statusCode: StatusCodes.Status404NotFound),
        CatalogOperation.Conflict => Results.Problem(
            detail: result.Problem, statusCode: StatusCodes.Status409Conflict),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
    };
}
