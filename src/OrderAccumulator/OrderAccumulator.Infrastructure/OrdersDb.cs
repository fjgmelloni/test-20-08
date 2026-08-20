using Flowa.Orders.Application;
using Flowa.Orders.Domain;
using Microsoft.EntityFrameworkCore;

namespace OrderAccumulator.Infrastructure;

public sealed class OrdersDbContext(DbContextOptions<OrdersDbContext> options) : DbContext(options)
{
    public DbSet<ProcessedOrder> Orders => Set<ProcessedOrder>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var order = modelBuilder.Entity<ProcessedOrder>();
        order.HasKey(x => x.Id);
        order.HasIndex(x => x.ClientOrderId).IsUnique();
        order.Property(x => x.Price).HasConversion<string>();
        order.Property(x => x.Status).HasConversion<string>();
        order.Property(x => x.Side).HasConversion<string>();
    }
}

public sealed class EfOrderRepository(OrdersDbContext db) : IOrderRepository
{
    public async Task<decimal> GetExposureAsync(string symbol, CancellationToken cancellationToken)
    {
        var orders = await db.Orders.AsNoTracking().Where(x => x.Symbol == symbol && x.Status == OrderStatus.Accepted).ToListAsync(cancellationToken);
        return orders.Sum(x => (x.Side == OrderSide.Buy ? 1m : -1m) * x.Price * x.Quantity);
    }

    public async Task SaveAsync(ProcessedOrder order, CancellationToken cancellationToken)
    {
        db.Orders.Add(order);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<ExposureDto>> GetExposuresAsync(CancellationToken cancellationToken)
    {
        var accepted = await db.Orders.AsNoTracking().Where(x => x.Status == OrderStatus.Accepted).ToListAsync(cancellationToken);
        return [.. new[] { "PETR4", "VALE3", "VIIA4" }.Select(symbol => new ExposureDto(symbol,
            accepted.Where(x => x.Symbol == symbol).Sum(x => (x.Side == OrderSide.Buy ? 1m : -1m) * x.Price * x.Quantity)))];
    }
}
