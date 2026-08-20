using Flowa.Orders.Application;
using Flowa.Orders.Domain;
namespace Flowa.Orders.UnitTests;
public sealed class ProcessOrderHandlerTests
{
    [Fact]
    public async Task Buy_IncreasesExposure()
    {
        var repository = new FakeRepository();
        var result = await new ProcessOrderHandler(repository).Handle(new(new OrderRequest("1", "PETR4", OrderSide.Buy, 100, 20m)));
        Assert.Equal(OrderStatus.Accepted, result.Status);
        Assert.Equal(2_000m, result.Exposure);
    }

    [Fact]
    public async Task Sell_DecreasesExposure()
    {
        var repository = new FakeRepository(-1_000m);
        var result = await new ProcessOrderHandler(repository).Handle(new(new OrderRequest("1", "VALE3", OrderSide.Sell, 100, 20m)));
        Assert.Equal(-3_000m, result.Exposure);
    }

    [Fact]
    public async Task OrderThatExceedsAbsoluteLimit_IsRejectedAndDoesNotChangeExposure()
    {
        var repository = new FakeRepository(99_999_900m);
        var result = await new ProcessOrderHandler(repository).Handle(new(new OrderRequest("1", "PETR4", OrderSide.Buy, 1, 101m)));
        Assert.Equal(OrderStatus.Rejected, result.Status);
        Assert.Equal(99_999_900m, result.Exposure);
        Assert.Equal(OrderStatus.Rejected, repository.Saved!.Status);
    }

    [Theory]
    [InlineData(99_999_000, 1000, 1, true)]
    [InlineData(-99_999_000, 1000, 2, true)]
    public async Task ExactLimit_IsAccepted(decimal initial, int quantity, int sideValue, bool expected)
    {
        var repository = new FakeRepository(initial);
        var side = (OrderSide)sideValue;
        var result = await new ProcessOrderHandler(repository).Handle(new(new OrderRequest("1", "VIIA4", side, quantity, 1m)));
        Assert.Equal(expected, result.Status == OrderStatus.Accepted);
    }

    private sealed class FakeRepository(decimal exposure = 0) : IOrderRepository
    {
        public ProcessedOrder? Saved { get; private set; }
        public Task<decimal> GetExposureAsync(string symbol, CancellationToken token) => Task.FromResult(exposure);
        public Task SaveAsync(ProcessedOrder order, CancellationToken token) { Saved = order; return Task.CompletedTask; }
        public Task<IReadOnlyCollection<ExposureDto>> GetExposuresAsync(CancellationToken token) => Task.FromResult<IReadOnlyCollection<ExposureDto>>([]);
    }
}
