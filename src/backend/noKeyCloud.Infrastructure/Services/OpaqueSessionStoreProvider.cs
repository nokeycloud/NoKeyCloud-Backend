using Microsoft.Extensions.Caching.Distributed;
using noKeyCloud.Application.Abstractions.Services;
using StackExchange.Redis;

namespace noKeyCloud.Infrastructure.Services;

public class OpaqueSessionStoreProvider(IDistributedCache cache) : IOpaqueSessionStore
{

    public async Task SaveSessionAsync(Guid sessionId, Guid userId, string serverLoginState, TimeSpan? expiry = null)
    {
        var ttl = expiry ?? TimeSpan.FromMinutes(5);
        await cache.SetStringAsync($"opaque:state:{sessionId}", serverLoginState, new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl });
        await cache.SetStringAsync($"opaque:user:{sessionId}", userId.ToString(), new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = ttl });
    }

    public async Task<string?> GetServerLoginStateAsync(Guid sessionId)
    {
        var val = await cache.GetStringAsync($"opaque:state:{sessionId}");
        return val;
    }

    public async Task<Guid?> GetUserIdAsync(Guid sessionId)
    {
        var val = await cache.GetStringAsync($"opaque:user:{sessionId}");
        return string.IsNullOrEmpty(val) ? null : Guid.Parse(val);
    }

    public async Task<bool> DeleteSessionAsync(Guid sessionId)
    {
        var stateKey = $"opaque:state:{sessionId}";
        var userKey = $"opaque:user:{sessionId}";
        
        await Task.WhenAll(
            cache.RemoveAsync($"opaque:state:{sessionId}"),
            cache.RemoveAsync($"opaque:user:{sessionId}")
        );

        var stateExists = await cache.GetStringAsync(stateKey) != null;
        var userExists = await cache.GetStringAsync(userKey) != null;

        return !stateExists && !userExists;
    }
}