using StackExchange.Redis;
using MoveCar.Api.Services;

namespace MoveCar.Api.Services;

public class RedisService : IRedisService
{
    private readonly IDatabase _db;

    public RedisService(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    public async Task<string?> GetStringAsync(string key)
    {
        return await _db.StringGetAsync(key);
    }

    public async Task SetStringAsync(string key, string value, TimeSpan? expiry = null)
    {
        var exp = expiry.HasValue ? (TimeSpan?)expiry.Value : null;
        await _db.StringSetAsync(key, value, exp, When.Always, CommandFlags.None);
    }

    public async Task<bool> KeyExistsAsync(string key)
    {
        return await _db.KeyExistsAsync(key);
    }
}
