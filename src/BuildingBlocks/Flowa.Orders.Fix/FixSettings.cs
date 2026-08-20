using QuickFix;
using QuickFix.Logger;
using QuickFix.Store;
namespace Flowa.Orders.Fix;
public static class FixSettings
{
    public static SessionSettings Load(string path) => new(path);
    public static ILogFactory Logs(SessionSettings settings) => new ScreenLogFactory(settings);
    public static IMessageStoreFactory Stores(SessionSettings settings) => new FileStoreFactory(settings);
}
