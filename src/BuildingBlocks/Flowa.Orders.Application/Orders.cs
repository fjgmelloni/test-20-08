using Flowa.Orders.Domain;

namespace Flowa.Orders.Application;

public sealed record ProcessOrderCommand(OrderRequest Order);
public sealed record OrderResult(string ClientOrderId, OrderStatus Status, decimal Exposure, string? Reason);
public sealed record ExposureDto(string Symbol, decimal Value);

public interface IOrderRepository
{
    Task<decimal> GetExposureAsync(string symbol, CancellationToken cancellationToken);
    Task SaveAsync(ProcessedOrder order, CancellationToken cancellationToken);
    Task<IReadOnlyCollection<ExposureDto>> GetExposuresAsync(CancellationToken cancellationToken);
}

public interface IOrderProcessingLock
{
    Task<IAsyncDisposable> AcquireAsync(string symbol, CancellationToken cancellationToken);
}

public sealed class InProcessOrderLock : IOrderProcessingLock
{
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> Locks = new();
    public async Task<IAsyncDisposable> AcquireAsync(string symbol, CancellationToken cancellationToken)
    {
        var semaphore = Locks.GetOrAdd(symbol, _ => new SemaphoreSlim(1, 1));
        await semaphore.WaitAsync(cancellationToken);
        return new Releaser(semaphore);
    }
    private sealed class Releaser(SemaphoreSlim semaphore) : IAsyncDisposable
    {
        public ValueTask DisposeAsync() { semaphore.Release(); return ValueTask.CompletedTask; }
    }
}

public sealed class ProcessOrderHandler(IOrderRepository repository, IOrderProcessingLock? processingLock = null)
{
    private readonly IOrderProcessingLock _processingLock = processingLock ?? new InProcessOrderLock();
    public async Task<OrderResult> Handle(ProcessOrderCommand command, CancellationToken cancellationToken = default)
    {
        var order = command.Order;
        await using var symbolLock = await _processingLock.AcquireAsync(order.Symbol, cancellationToken);
        var current = await repository.GetExposureAsync(order.Symbol, cancellationToken);
        var next = ExposurePolicy.CalculateNext(current, order);
        var accepted = ExposurePolicy.IsWithinLimit(next);
        var reason = accepted ? null : $"Limite de exposição de R$ {ExposurePolicy.Limit:N2} excedido.";
        var processed = new ProcessedOrder(Guid.NewGuid(), order.ClientOrderId, order.Symbol, order.Side,
            order.Quantity, order.Price, accepted ? OrderStatus.Accepted : OrderStatus.Rejected, reason, DateTimeOffset.UtcNow);
        await repository.SaveAsync(processed, cancellationToken);
        return new(order.ClientOrderId, processed.Status, accepted ? next : current, reason);
    }
}
