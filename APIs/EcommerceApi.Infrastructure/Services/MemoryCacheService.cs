using System.Collections.Concurrent;
using EcommerceApi.Application.Interfaces;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;

namespace EcommerceApi.Infrastructure.Services;

public class MemoryCacheService(IMemoryCache memoryCache, ILogger<MemoryCacheService> logger) : ICacheService
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> _locks = new();

    public Task<T?> GetAsync<T>(string key)
    {
        memoryCache.TryGetValue(key, out T? value);
        return Task.FromResult(value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null)
    {
        var cacheEntryOptions = new MemoryCacheEntryOptions();

        if (expiration.HasValue)
        {
            cacheEntryOptions.SetAbsoluteExpiration(expiration.Value);
        }
        else
        {
            // Default expiration to 1 hour if not specified
            cacheEntryOptions.SetAbsoluteExpiration(TimeSpan.FromHours(1));
        }

        memoryCache.Set(key, value, cacheEntryOptions);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        memoryCache.Remove(key);
        _locks.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public async Task<T> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan? expiration = null)
    {
        // Fast path: check cache without locking
        if (memoryCache.TryGetValue(key, out T? cachedValue))
        {
            logger.LogInformation("Cache HIT for {CacheKey}", key);
            return cachedValue!;
        }

        // Slow path: acquire per-key lock to prevent stampede
        var lockObj = _locks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));

        await lockObj.WaitAsync();
        try
        {
            // Double-check after acquiring lock
            if (memoryCache.TryGetValue(key, out cachedValue))
            {
                logger.LogInformation("Cache HIT (after lock) for {CacheKey}", key);
                return cachedValue!;
            }

            logger.LogInformation("Cache MISS for {CacheKey}. Fetching data...", key);

            var value = await factory();

            await SetAsync(key, value, expiration);

            return value;
        }
        finally
        {
            lockObj.Release();
        }
    }
}
