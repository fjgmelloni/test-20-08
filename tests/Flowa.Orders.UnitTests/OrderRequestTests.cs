using Flowa.Orders.Domain;
namespace Flowa.Orders.UnitTests;
public sealed class OrderRequestTests
{
    [Theory]
    [InlineData("ABCD4", 10, 10)]
    [InlineData("PETR4", 0, 10)]
    [InlineData("PETR4", 100000, 10)]
    [InlineData("PETR4", 1, 1000)]
    [InlineData("PETR4", 1, 10.001)]
    public void Create_WithInvalidValues_Throws(string symbol, int quantity, decimal price) =>
        Assert.Throws<DomainException>(() => OrderRequest.Create("order-1", symbol, OrderSide.Buy, quantity, price));

    [Fact]
    public void Create_WithValidValues_ReturnsOrder()
    {
        var order = OrderRequest.Create("order-1", "PETR4", OrderSide.Buy, 99_999, 999.99m);
        Assert.Equal(99_999, order.Quantity);
    }
}
