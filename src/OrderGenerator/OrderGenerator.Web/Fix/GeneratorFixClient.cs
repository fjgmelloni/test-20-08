using System.Collections.Concurrent;
using Flowa.Orders.Domain;
using Flowa.Orders.Fix;
using QuickFix;
using QuickFix.Fields;
namespace OrderGenerator.Web.Fix;

public sealed record FixOrderResponse(string ClientOrderId, string Status, string Message);

public sealed class GeneratorFixClient(ILogger<GeneratorFixClient> logger) : IApplication
{
    private readonly ConcurrentDictionary<string, TaskCompletionSource<FixOrderResponse>> _pending = new();
    private SessionID? _session;
    public bool IsConnected => _session is not null && Session.LookupSession(_session)?.IsLoggedOn == true;

    public async Task<FixOrderResponse> SendAsync(OrderRequest order, CancellationToken cancellationToken)
    {
        if (!IsConnected) throw new InvalidOperationException("A sessão FIX ainda não está conectada ao acumulador.");
        var completion = new TaskCompletionSource<FixOrderResponse>(TaskCreationOptions.RunContinuationsAsynchronously);
        if (!_pending.TryAdd(order.ClientOrderId, completion)) throw new InvalidOperationException("Identificador de ordem duplicado.");
        using var registration = cancellationToken.Register(() => completion.TrySetCanceled(cancellationToken));
        try { Session.SendToTarget(order.ToFix(), _session!); return await completion.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken); }
        finally { _pending.TryRemove(order.ClientOrderId, out _); }
    }

    public void FromApp(Message message, SessionID sessionId)
    {
        if (message is not QuickFix.FIX44.ExecutionReport report) return;
        var id = report.ClOrdID.Value;
        var accepted = report.ExecType.Value == ExecType.NEW;
        var detail = report.IsSetField(Tags.Text) ? report.Text.Value : accepted ? "Ordem aceita." : "Ordem rejeitada.";
        if (_pending.TryGetValue(id, out var completion)) completion.TrySetResult(new(id, accepted ? "Accepted" : "Rejected", detail));
    }
    public void OnLogon(SessionID sessionId) { _session = sessionId; logger.LogInformation("Sessão FIX conectada: {Session}", sessionId); }
    public void OnLogout(SessionID sessionId) { _session = null; logger.LogWarning("Sessão FIX desconectada: {Session}", sessionId); }
    public void OnCreate(SessionID sessionId) { }
    public void FromAdmin(Message message, SessionID sessionId) { }
    public void ToAdmin(Message message, SessionID sessionId) { }
    public void ToApp(Message message, SessionID sessionId) { }
}
