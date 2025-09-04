using Microsoft.Extensions.Options;
using ReadCircle.Core.Common;
using ReadCircle.Core.Interfaces.Infrastructure;
using StackExchange.Redis;
using System.Text.Json;

namespace ReadCircle.Infrastructure.Services;

public class RedisCacheService : ICacheService
{
    private readonly IDatabase _database;
    private readonly RedisCacheSettings _settings;
    private readonly IConnectionMultiplexer _connectionMultiplexer;
    
    public RedisCacheService(IConnectionMultiplexer connectionMultiplexer, IOptions<RedisCacheSettings> settings)
    {
        _connectionMultiplexer = connectionMultiplexer;
        _settings = settings.Value;
        _database = _connectionMultiplexer.GetDatabase(_settings.Database);
    }
    
    public async Task<T?> GetAsync<T>(string key) where T : class
    {
        var cacheKey = GetCacheKey(key);
        var value = await _database.StringGetAsync(cacheKey);
        
        if (!value.HasValue)
        {
            return null;
        }
        
        return JsonSerializer.Deserialize<T>(value!);
    }
    
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null) where T : class
    {
        var cacheKey = GetCacheKey(key);
        var serializedValue = JsonSerializer.Serialize(value);
        var expirationTime = expiration ?? TimeSpan.Parse(_settings.DefaultExpiration);
        
        await _database.StringSetAsync(cacheKey, serializedValue, expirationTime);
    }
    
    public async Task RemoveAsync(string key)
    {
        var cacheKey = GetCacheKey(key);
        await _database.KeyDeleteAsync(cacheKey);
    }
    
    public async Task RemoveByPatternAsync(string pattern)
    {
        var server = _connectionMultiplexer.GetServer(_connectionMultiplexer.GetEndPoints().First());
        var keys = server.Keys(pattern: GetCacheKey(pattern));
        
        if (keys.Any())
        {
            await _database.KeyDeleteAsync(keys.ToArray());
        }
    }
    
    public async Task<bool> ExistsAsync(string key)
    {
        var cacheKey = GetCacheKey(key);
        return await _database.KeyExistsAsync(cacheKey);
    }
    
    public async Task ClearAllAsync()
    {
        var server = _connectionMultiplexer.GetServer(_connectionMultiplexer.GetEndPoints().First());
        await server.FlushDatabaseAsync(_settings.Database);
    }
    
    public async Task SetStringAsync(string key, string value, TimeSpan? expiration = null)
    {
        var cacheKey = GetCacheKey(key);
        var expirationTime = expiration ?? TimeSpan.Parse(_settings.DefaultExpiration);
        
        await _database.StringSetAsync(cacheKey, value, expirationTime);
    }
    
    public async Task<string?> GetStringAsync(string key)
    {
        var cacheKey = GetCacheKey(key);
        return await _database.StringGetAsync(cacheKey);
    }
    
    private string GetCacheKey(string key)
    {
        return $"{_settings.KeyPrefix}{key}";
    }
}