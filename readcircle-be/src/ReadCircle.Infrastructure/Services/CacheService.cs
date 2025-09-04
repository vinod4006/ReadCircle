using Microsoft.Extensions.Caching.Distributed;
using ReadCircle.Core.Interfaces.Infrastructure;
using StackExchange.Redis;
using System.Text.Json;

namespace ReadCircle.Infrastructure.Services;

public class CacheService : ICacheService
{
    private readonly IDatabase _database;
    private readonly IDistributedCache _distributedCache;
    private readonly string _keyPrefix;

    public CacheService(IConnectionMultiplexer redis, IDistributedCache distributedCache)
    {
        _database = redis.GetDatabase();
        _distributedCache = distributedCache;
        _keyPrefix = "readcircle:";
    }

    public async Task<T?> GetAsync<T>(string key) where T : class
    {
        var fullKey = _keyPrefix + key;
        var value = await _database.StringGetAsync(fullKey);
        
        if (!value.HasValue)
            return null;

        try
        {
            return JsonSerializer.Deserialize<T>(value!);
        }
        catch (JsonException)
        {
            // If deserialization fails, remove the corrupted cache entry
            await _database.KeyDeleteAsync(fullKey);
            return null;
        }
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) where T : class
    {
        var fullKey = _keyPrefix + key;
        var serializedValue = JsonSerializer.Serialize(value);
        
        if (expiration.HasValue)
        {
            await _database.StringSetAsync(fullKey, serializedValue, expiration.Value);
        }
        else
        {
            await _database.StringSetAsync(fullKey, serializedValue, TimeSpan.FromHours(1)); // Default 1 hour
        }
    }

    public async Task RemoveAsync(string key)
    {
        var fullKey = _keyPrefix + key;
        await _database.KeyDeleteAsync(fullKey);
    }

    public async Task RemoveByPatternAsync(string pattern)
    {
        var server = _database.Multiplexer.GetServer(_database.Multiplexer.GetEndPoints().First());
        var keys = server.Keys(pattern: _keyPrefix + pattern);
        
        foreach (var key in keys)
        {
            await _database.KeyDeleteAsync(key);
        }
    }

    public async Task<bool> ExistsAsync(string key)
    {
        var fullKey = _keyPrefix + key;
        return await _database.KeyExistsAsync(fullKey);
    }

    public async Task ClearAllAsync()
    {
        var server = _database.Multiplexer.GetServer(_database.Multiplexer.GetEndPoints().First());
        await server.FlushDatabaseAsync();
    }

    public async Task SetStringAsync(string key, string value, TimeSpan? expiration = null)
    {
        var fullKey = _keyPrefix + key;
        
        if (expiration.HasValue)
        {
            await _database.StringSetAsync(fullKey, value, expiration.Value);
        }
        else
        {
            await _database.StringSetAsync(fullKey, value, TimeSpan.FromHours(1)); // Default 1 hour
        }
    }

    public async Task<string?> GetStringAsync(string key)
    {
        var fullKey = _keyPrefix + key;
        return await _database.StringGetAsync(fullKey);
    }
}