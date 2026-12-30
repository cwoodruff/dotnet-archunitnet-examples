using Acme.Ordering.Application;
using Acme.Ordering.Contracts;

namespace Acme.Ordering.Api;

/// <summary>
/// Transport adapter. Every endpoint translates HTTP to a use case and a use
/// case result back to a status code — no business rules live here, and no
/// domain type crosses the wire.
/// </summary>
public static class OrderingEndpoints
{
    public static IEndpointRouteBuilder MapOrderingEndpoints(this IEndpointRouteBuilder app)
    {
        var orders = app.MapGroup("/orders").WithTags("Orders");

        orders.MapPost("/", PlaceAsync)
            .WithName("PlaceOrder")
            .WithSummary("Place a new order.");

        orders.MapGet("/", ListAsync)
            .WithName("ListOrders")
            .WithSummary("List orders, optionally filtered by status.");

        orders.MapGet("/{id:guid}", GetAsync)
            .WithName("GetOrder")
            .WithSummary("Fetch a single order.");

        orders.MapPost("/{id:guid}/confirm", ConfirmAsync)
            .WithName("ConfirmOrder")
            .WithSummary("Confirm a placed order.");

        orders.MapPost("/{id:guid}/cancel", CancelAsync)
            .WithName("CancelOrder")
            .WithSummary("Cancel an order that has not been confirmed.");

        return app;
    }

    private static async Task<IResult> PlaceAsync(
        PlaceOrderRequest request,
        PlaceOrderHandler handler,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reference))
        {
            return Results.ValidationProblem(new Dictionary<string, string[]>
            {
                ["reference"] = ["A reference is required."],
            });
        }

        var result = await handler.HandleAsync(request, cancellationToken);

        return result.Operation switch
        {
            OrderOperation.Succeeded => Results.Created(
                $"/orders/{result.Order!.Id}", result.Order),
            OrderOperation.Conflict => Results.Problem(
                detail: result.Problem, statusCode: StatusCodes.Status409Conflict),
            _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
        };
    }

    private static async Task<IResult> ListAsync(
        ListOrdersHandler handler,
        CancellationToken cancellationToken,
        string? status = null) =>
        Results.Ok(await handler.HandleAsync(status, cancellationToken));

    private static async Task<IResult> GetAsync(
        Guid id,
        GetOrderHandler handler,
        CancellationToken cancellationToken) =>
        Translate(await handler.HandleAsync(id, cancellationToken));

    private static async Task<IResult> ConfirmAsync(
        Guid id,
        ConfirmOrderHandler handler,
        CancellationToken cancellationToken) =>
        Translate(await handler.HandleAsync(id, cancellationToken));

    private static async Task<IResult> CancelAsync(
        Guid id,
        CancelOrderHandler handler,
        CancellationToken cancellationToken) =>
        Translate(await handler.HandleAsync(id, cancellationToken));

    private static IResult Translate(OrderResult result) => result.Operation switch
    {
        OrderOperation.Succeeded => Results.Ok(result.Order),
        OrderOperation.NotFound => Results.Problem(
            detail: "Order not found.", statusCode: StatusCodes.Status404NotFound),
        OrderOperation.Conflict => Results.Problem(
            detail: result.Problem, statusCode: StatusCodes.Status409Conflict),
        _ => Results.Problem(statusCode: StatusCodes.Status500InternalServerError),
    };
}
