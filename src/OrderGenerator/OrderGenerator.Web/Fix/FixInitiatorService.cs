using Flowa.Orders.Fix;
using QuickFix;
using QuickFix.Transport;
namespace OrderGenerator.Web.Fix;
public sealed class FixInitiatorService(GeneratorFixClient client, IWebHostEnvironment environment) : IHostedService
{
    private SocketInitiator? _initiator;
    public Task StartAsync(CancellationToken token) { var settings = FixSettings.Load(Path.Combine(environment.ContentRootPath, "Config", "initiator.cfg")); _initiator = new(client, FixSettings.Stores(settings), settings, FixSettings.Logs(settings)); _initiator.Start(); return Task.CompletedTask; }
    public Task StopAsync(CancellationToken token) { _initiator?.Stop(); _initiator?.Dispose(); return Task.CompletedTask; }
}
