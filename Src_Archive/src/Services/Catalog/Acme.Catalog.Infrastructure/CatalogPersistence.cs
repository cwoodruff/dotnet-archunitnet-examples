using Acme.Catalog.Application;
using Acme.Catalog.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Acme.Catalog.Infrastructure;

/// <summary>Marker used to locate this assembly.</summary>
public sealed class InfrastructureAssemblyMarker;

/// <summary>
/// Catalog owns its own store. Ordering's context does not exist here, and this
/// type never leaves the Infrastructure assembly.
/// </summary>
public sealed class CatalogDbContext(DbContextOptions<CatalogDbContext> options)
    : DbContext(options)
{
    public DbSet<CatalogItem> Items => Set<CatalogItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CatalogItem>(item =>
        {
            item.HasKey(i => i.Id);

            item.Property(i => i.Id)
                .HasConversion(id => id.Value, value => new CatalogItemId(value))
                .ValueGeneratedNever();

            item.Property(i => i.Sku).IsRequired().HasMaxLength(64);
            item.Property(i => i.Name).IsRequired().HasMaxLength(256);
            item.Property(i => i.Currency).IsRequired().HasMaxLength(3);
            item.Property(i => i.PriceAmount).IsRequired();
            item.Property(i => i.StockOnHand).IsRequired();
            item.Property(i => i.IsDiscontinued).IsRequired();
            item.Property(i => i.AddedAt).IsRequired();

            item.HasIndex(i => i.Sku).IsUnique();
        });
    }
}

public sealed class CatalogItemRepository(CatalogDbContext context) : ICatalogItemRepository
{
    public async Task<CatalogItem?> FindAsync(
        CatalogItemId id,
        CancellationToken cancellationToken) =>
        await context.Items.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<CatalogItem?> FindBySkuAsync(
        string sku,
        CancellationToken cancellationToken)
    {
        var normalised = sku.Trim().ToUpperInvariant();

        return await context.Items
            .FirstOrDefaultAsync(i => i.Sku == normalised, cancellationToken);
    }

    public async Task<IReadOnlyList<CatalogItem>> ListAsync(
        bool availableOnly,
        CancellationToken cancellationToken)
    {
        var query = context.Items.AsQueryable();

        if (availableOnly)
        {
            query = query.Where(i => !i.IsDiscontinued && i.StockOnHand > 0);
        }

        return await query.OrderBy(i => i.Sku).ToListAsync(cancellationToken);
    }

    public async Task AddAsync(CatalogItem item, CancellationToken cancellationToken) =>
        await context.Items.AddAsync(item, cancellationToken);

    public Task SaveChangesAsync(CancellationToken cancellationToken) =>
        context.SaveChangesAsync(cancellationToken);
}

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
/// The composition root calls this instead of touching EF Core itself, because
/// the architecture rules forbid the Api layer from referencing persistence.
/// </summary>
public static class CatalogInfrastructureServiceCollectionExtensions
{
    public static IServiceCollection AddCatalogInfrastructure(
        this IServiceCollection services,
        string databaseName)
    {
        services.AddDbContext<CatalogDbContext>(options =>
            options.UseInMemoryDatabase(databaseName));

        services.AddScoped<ICatalogItemRepository, CatalogItemRepository>();
        services.AddSingleton<IIntegrationEventPublisher, LoggingIntegrationEventPublisher>();

        return services;
    }

    /// <summary>
    /// Seeds a handful of items so a freshly started service returns something
    /// useful from GET /catalog/items. Infrastructure owns this because seeding
    /// is a persistence concern.
    /// </summary>
    public static async Task SeedCatalogAsync(
        this IServiceProvider services,
        TimeProvider timeProvider,
        CancellationToken cancellationToken = default)
    {
        using var scope = services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<CatalogDbContext>();

        if (await context.Items.AnyAsync(cancellationToken))
        {
            return;
        }

        var now = timeProvider.GetUtcNow();

        context.Items.AddRange(
            CatalogItem.Add("SKU-COFFEE-001", "Dark roast coffee, 1kg", 18.50m, "USD", 120, now),
            CatalogItem.Add("SKU-MUG-014", "Stoneware mug, 350ml", 9.00m, "USD", 48, now),
            CatalogItem.Add("SKU-FILTER-007", "Paper filters, 200 count", 4.25m, "USD", 0, now));

        await context.SaveChangesAsync(cancellationToken);
    }
}
