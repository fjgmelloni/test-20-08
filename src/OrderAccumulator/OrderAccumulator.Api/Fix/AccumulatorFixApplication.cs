using Flowa.Orders.Application;
using Flowa.Orders.Domain;
using Flowa.Orders.Fix;
using QuickFix;
using QuickFix.Fields;
namespace OrderAccumulator.Api.Fix;
public sealed class AccumulatorFixApplication(IServiceScopeFactory scopes, ILogger<AccumulatorFixApplication> logger) : IApplication
{
    public void FromApp(Message message, SessionID sessionId) { if (message is QuickFix.FIX44.NewOrderSingle order) _ = ProcessAsync(order, sessionId); }
    private async Task ProcessAsync(QuickFix.FIX44.NewOrderSingle message, SessionID sessionId)
    {
        OrderResult result;
        try { using var scope = scopes.CreateScope(); result = await scope.ServiceProvider.GetRequiredService<ProcessOrderHandler>().Handle(new ProcessOrderCommand(message.ToDomain())); }
        catch (Exception ex) { logger.LogError(ex, "Falha ao processar {ClOrdId}", message.ClOrdID.Value); result = new(message.ClOrdID.Value, OrderStatus.Rejected, 0, ex.Message); }
        var accepted = result.Status == OrderStatus.Accepted;
        var report = new QuickFix.FIX44.ExecutionReport(new OrderID(Guid.NewGuid().ToString("N")), new ExecID(Guid.NewGuid().ToString("N")), new ExecType(accepted ? ExecType.NEW : ExecType.REJECTED), new OrdStatus(accepted ? OrdStatus.NEW : OrdStatus.REJECTED), message.Symbol, message.Side, new LeavesQty(accepted ? message.OrderQty.Value : 0), new CumQty(0), new AvgPx(0)) { ClOrdID = message.ClOrdID };
        if (!accepted) report.Text = new Text(result.Reason ?? "Ordem rejeitada.");
        Session.SendToTarget(report, sessionId);
    }
    public void FromAdmin(Message message, SessionID sessionId) { }
    public void OnCreate(SessionID sessionId) { }
    public void OnLogon(SessionID sessionId) => logger.LogInformation("Sessão FIX conectada: {Session}", sessionId);
    public void OnLogout(SessionID sessionId) => logger.LogInformation("Sessão FIX desconectada: {Session}", sessionId);
    public void ToAdmin(Message message, SessionID sessionId) { }
    public void ToApp(Message message, SessionID sessionId) { }
}
