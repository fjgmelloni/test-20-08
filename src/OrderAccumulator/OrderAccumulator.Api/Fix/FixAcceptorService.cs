using Flowa.Orders.Fix;
using QuickFix;
namespace OrderAccumulator.Api.Fix;
public sealed class FixAcceptorService(AccumulatorFixApplication application, IWebHostEnvironment environment) : IHostedService
{
    private ThreadedSocketAcceptor? _acceptor;
    public Task StartAsync(CancellationToken token) { var settings = FixSettings.Load(Path.Combine(environment.ContentRootPath, "Config", "acceptor.cfg")); _acceptor = new(application, FixSettings.Stores(settings), settings, FixSettings.Logs(settings)); _acceptor.Start(); return Task.CompletedTask; }
    public Task StopAsync(CancellationToken token) { _acceptor?.Stop(); _acceptor?.Dispose(); return Task.CompletedTask; }
}
