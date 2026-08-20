using Flowa.Orders.Domain;
using QuickFix.Fields;
namespace Flowa.Orders.Fix;
public static class FixMappings
{
    public static QuickFix.FIX44.NewOrderSingle ToFix(this OrderRequest order) => new(new ClOrdID(order.ClientOrderId), new Symbol(order.Symbol), new Side(order.Side == OrderSide.Buy ? Side.BUY : Side.SELL), new TransactTime(DateTime.UtcNow), new OrdType(OrdType.LIMIT)) { OrderQty = new OrderQty(order.Quantity), Price = new Price(order.Price), TimeInForce = new TimeInForce(TimeInForce.DAY) };
    public static OrderRequest ToDomain(this QuickFix.FIX44.NewOrderSingle message) => OrderRequest.Create(message.ClOrdID.Value, message.Symbol.Value, message.Side.Value == Side.BUY ? OrderSide.Buy : OrderSide.Sell, decimal.ToInt32(message.OrderQty.Value), message.Price.Value);
}
