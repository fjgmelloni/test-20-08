using Flowa.Orders.Application;
using StackExchange.Redis;

namespace OrderAccumulator.Infrastructure;

public sealed class RedisOrderProcessingLock(IConnectionMultiplexer connection) : IOrderProcessingLock
{
    private static readonly TimeSpan LeaseTime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(50);

    public async Task<IAsyncDisposable> AcquireAsync(string symbol, CancellationToken cancellationToken)
    {
        var database = connection.GetDatabase();
        var key = $"orders:lock:{symbol}";
        var token = Guid.NewGuid().ToString("N");
        while (!await database.StringSetAsync(key, token, LeaseTime, When.NotExists))
            await Task.Delay(RetryDelay, cancellationToken);
        return new RedisLock(database, key, token);
    }

    private sealed class RedisLock(IDatabase database, RedisKey key, RedisValue token) : IAsyncDisposable
    {
        private const string ReleaseScript = "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end";
        public async ValueTask DisposeAsync() =>
            await database.ScriptEvaluateAsync(ReleaseScript, [key], [token]);
    }
}
