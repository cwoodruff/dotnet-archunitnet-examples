using Acme.Ordering.Application;
using Acme.Ordering.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Acme.Ordering.Infrastructure;

/// <summary>Marker used to locate this assembly.</summary>
public sealed class InfrastructureAssemblyMarker;

/// <summary>
/// This service owns its own store. No other service's context lives here, and
/// this type never leaves the Infrastructure assembly.
/// </summary>
public sealed class OrderingDbContext(DbContextOptions<OrderingDbContext> options)
    : DbContext(options)
{
    public DbSet<Order> Orders => Set<Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Order>(order =>
        {
            order.HasKey(o => o.Id);

            // Strongly typed id stored as its primitive.
            order.Property(o => o.Id)
                .HasConversion(id => id.Value, value => new OrderId(value))
                .ValueGeneratedNever();

            order.Property(o => o.Reference).IsRequired().HasMaxLength(64);
            order.Property(o => o.Currency).IsRequired().HasMaxLength(3);
            order.Property(o => o.Status).HasConversion<string>().HasMaxLength(16);
            order.Property(o => o.PlacedAt).IsRequired();

            // Lines are owned by the order: no identity of their own outside it.
            order.OwnsMany(o => o.Lines, line =>
            {
                line.WithOwner();
                line.Property(l => l.Sku).IsRequired().HasMaxLength(64);
                line.Property(l => l.Quantity).IsRequired();
                line.Property(l => l.UnitPriceAmount).IsRequired();
                line.Property(l => l.Currency).IsRequired().HasMaxLength(3);
            });

            order.Navigation(o => o.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);
        });
    }
}

public sealed class OrderRepository(OrderingDbContext context) : IOrderRepository
{
    public async Task<Order?> FindAsync(OrderId id, CancellationToken cancellationToken) =>
        await context.Orders.FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Order>> ListAsync(
        OrderStatus? status,
        CancellationToken cancellationToken)
    {
        var query = context.Orders.AsQueryable();

        if (status is not null)
        {
            query = query.Where(o => o.Status == status);
        }

        return await query.OrderByDescending(o => o.PlacedAt).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken) =>
        await context.Orders.AddAsync(order, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);
}

/// <summary>
/// Stand-in for a real broker. Swapping this for Service Bus is a one-line
/// change here and no change anywhere else — which is the point of the port.
/// </summary>
public sealed class LoggingIntegrationEventPublisher(
    ILogger<LoggingIntegrationEventPublisher> logger) : IIntegrationEventPublisher
{
    public Task PublishAsync(object integrationEvent, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Published {EventType}: {@Event}",
            integrationEvent.GetType().Name,
            integrationEvent);

        return Task.CompletedTask;
    }
}

/// <summary>
/// The composition root calls this instead of touching EF Core itself.
/// <para>
/// That is not stylistic. The architecture rule "only Infrastructure may use
/// persistence" is enforced against the Api layer too, so a direct
/// <c>AddDbContext</c> call in Program would fail the build. Keeping
/// registration here is what lets the rule stay strict.
/// </para>
/// </summary>
public static class OrderingInfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddOrderingInfrastructure(
        this IServiceCollection services,
        string databaseName)
    {
        services.AddDbContext<OrderingDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));

        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddSingleton<IIntegrationEventPublisher, LoggingIntegrationEventPublisher>();

        return services;
    }
}
