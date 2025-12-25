using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using TradingCardCommerce.Application.Services;

namespace TradingCardCommerce.Infrastructure.Services;

/// <summary>
/// In-memory cache service implementation using IMemoryCache.
/// 
/// CACHING BEST PRACTICES: In-Memory Caching
/// ==========================================
/// This implementation uses ASP.NET Core's IMemoryCache, which is:
/// 1. Thread-safe: Can be used concurrently from multiple threads
/// 2. Memory-efficient: Automatically evicts entries when memory pressure occurs
/// 3. Fast: O(1) lookup time for cached values
/// 4. Simple: No external dependencies required
/// 
/// When to Use In-Memory Cache:
/// ============================
/// ✅ Single-server applications
/// ✅ Development and testing
/// ✅ Small to medium datasets
/// ✅ Data that doesn't need to be shared across servers
/// 
/// When NOT to Use In-Memory Cache:
/// ================================
/// ❌ Multi-server deployments (use distributed cache like Redis)
/// ❌ Very large datasets (memory constraints)
/// ❌ Data that must be consistent across servers
/// 
/// Cache Key Naming Convention:
/// ============================
/// Use hierarchical keys: "entity:operation:id" or "entity:operation:filter"
/// Examples:
/// - "users:all"
/// - "users:byid:123"
/// - "listings:all"
/// - "listings:byseller:456"
/// 
/// This makes cache invalidation easier (e.g., invalidate "users:*" when user changes)
/// </summary>
public class CacheService : ICacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly ILogger<CacheService> _logger;
    private readonly CacheOptions _options;

    // Track cache keys for pattern-based invalidation
    // In production with distributed cache, use Redis SCAN or similar
    private readonly HashSet<string> _cacheKeys = new();

    public CacheService(
        IMemoryCache memoryCache,
        ILogger<CacheService> logger,
        IOptions<CacheOptions> options)
    {
        _memoryCache = memoryCache;
        _logger = logger;
        _options = options.Value;
    }

    /// <summary>
    /// Gets a value from cache.
    /// 
    /// CACHING BEST PRACTICE: Cache Hit vs Cache Miss
    /// ================================================
    /// - Cache Hit: Value found in cache (fast, no database query)
    /// - Cache Miss: Value not in cache (slower, requires database query)
    /// 
    /// We log cache misses for monitoring cache effectiveness.
    /// </summary>
    public T? Get<T>(string key) where T : class
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Cache key cannot be null or empty", nameof(key));
        }

        if (_memoryCache.TryGetValue(key, out var cachedValue) && cachedValue is T typedValue)
        {
            _logger.LogDebug("Cache hit for key: {CacheKey}", key);
            return typedValue;
        }

        _logger.LogDebug("Cache miss for key: {CacheKey}", key);
        return null;
    }

    /// <summary>
    /// Gets a value from cache asynchronously.
    /// </summary>
    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class
    {
        return Task.FromResult(Get<T>(key));
    }

    /// <summary>
    /// Sets a value in cache with expiration.
    /// 
    /// CACHING BEST PRACTICE: Cache Expiration
    /// ========================================
    /// Always set expiration times to prevent stale data:
    /// - Short TTL (Time To Live): Frequently changing data (e.g., listings: 5 minutes)
    /// - Medium TTL: Moderately changing data (e.g., users: 15 minutes)
    /// - Long TTL: Rarely changing data (e.g., trading cards: 1 hour)
    /// 
    /// Sliding Expiration vs Absolute Expiration:
    /// - Absolute: Cache expires at fixed time (e.g., "expires at 3:00 PM")
    /// - Sliding: Cache expires after inactivity (e.g., "expires 5 minutes after last access")
    /// 
    /// We use absolute expiration for predictable cache behavior.
    /// </summary>
    public void Set<T>(string key, T value, TimeSpan? expiration = null) where T : class
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new ArgumentException("Cache key cannot be null or empty", nameof(key));
        }

        if (value == null)
        {
            _logger.LogWarning("Attempted to cache null value for key: {CacheKey}", key);
            return;
        }

        var cacheOptions = new MemoryCacheEntryOptions
        {
            // Use provided expiration or default from configuration
            AbsoluteExpirationRelativeToNow = expiration ?? TimeSpan.FromMinutes(_options.DefaultExpirationMinutes),
            
            // Set priority to Normal (can be evicted under memory pressure)
            Priority = CacheItemPriority.Normal
        };

        // Register callback for cache eviction (useful for cleanup)
        // CACHING BEST PRACTICE: Post-Eviction Callbacks
        // ================================================
        // PostEvictionCallbacks is read-only, so we use RegisterPostEvictionCallback
        cacheOptions.RegisterPostEvictionCallback((key, value, reason, state) =>
        {
            _logger.LogDebug("Cache entry evicted: {CacheKey}, Reason: {EvictionReason}", key, reason);
            _cacheKeys.Remove(key?.ToString() ?? string.Empty);
        });

        _memoryCache.Set(key, value, cacheOptions);
        _cacheKeys.Add(key);
        
        _logger.LogDebug("Cached value for key: {CacheKey}, Expiration: {Expiration}", 
            key, cacheOptions.AbsoluteExpirationRelativeToNow);
    }

    /// <summary>
    /// Sets a value in cache asynchronously.
    /// </summary>
    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class
    {
        Set(key, value, expiration);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Removes a value from cache.
    /// 
    /// CACHING BEST PRACTICE: Cache Invalidation
    /// ==========================================
    /// Invalidate cache when data changes to prevent serving stale data:
    /// - On Create: Invalidate list caches (e.g., "users:all")
    /// - On Update: Invalidate both item and list caches
    /// - On Delete: Invalidate both item and list caches
    /// 
    /// Example: When a user is updated, invalidate:
    /// - "users:all" (list cache)
    /// - "users:byid:{userId}" (item cache)
    /// </summary>
    public void Remove(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return;
        }

        _memoryCache.Remove(key);
        _cacheKeys.Remove(key);
        _logger.LogDebug("Removed cache entry: {CacheKey}", key);
    }

    /// <summary>
    /// Removes a value from cache asynchronously.
    /// </summary>
    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        Remove(key);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Removes all cache entries matching a pattern.
    /// 
    /// CACHING BEST PRACTICE: Pattern-Based Invalidation
    /// =================================================
    /// When related data changes, invalidate all related cache entries:
    /// - "users:*" - All user-related caches
    /// - "listings:*" - All listing-related caches
    /// 
    /// This ensures data consistency after updates.
    /// 
    /// Note: In-memory cache doesn't support pattern matching natively.
    /// For production with distributed cache (Redis), use SCAN command.
    /// </summary>
    public void RemoveByPattern(string pattern)
    {
        if (string.IsNullOrWhiteSpace(pattern))
        {
            return;
        }

        // Simple pattern matching (supports * wildcard at end)
        // For production, use Redis SCAN or similar
        var keysToRemove = _cacheKeys
            .Where(key => pattern.EndsWith("*") 
                ? key.StartsWith(pattern.TrimEnd('*'), StringComparison.OrdinalIgnoreCase)
                : key.Equals(pattern, StringComparison.OrdinalIgnoreCase))
            .ToList();

        foreach (var key in keysToRemove)
        {
            Remove(key);
        }

        _logger.LogInformation("Removed {Count} cache entries matching pattern: {Pattern}", 
            keysToRemove.Count, pattern);
    }

    /// <summary>
    /// Removes all cache entries matching a pattern asynchronously.
    /// </summary>
    public Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default)
    {
        RemoveByPattern(pattern);
        return Task.CompletedTask;
    }

    /// <summary>
    /// Clears all cache entries.
    /// 
    /// WARNING: Use only for testing or emergency scenarios.
    /// In production, prefer targeted invalidation.
    /// </summary>
    public void Clear()
    {
        // Note: IMemoryCache doesn't have a Clear() method
        // We need to remove entries individually
        var keysToRemove = _cacheKeys.ToList();
        foreach (var key in keysToRemove)
        {
            _memoryCache.Remove(key);
        }
        _cacheKeys.Clear();
        
        _logger.LogWarning("Cleared all cache entries ({Count} entries)", keysToRemove.Count);
    }

    /// <summary>
    /// Clears all cache entries asynchronously.
    /// </summary>
    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        Clear();
        return Task.CompletedTask;
    }
}

/// <summary>
/// Cache configuration options.
/// </summary>
public class CacheOptions
{
    /// <summary>
    /// Default expiration time in minutes for cache entries.
    /// </summary>
    public int DefaultExpirationMinutes { get; set; } = 15;

    /// <summary>
    /// Enable or disable caching globally.
    /// Useful for testing or emergency scenarios.
    /// </summary>
    public bool Enabled { get; set; } = true;
}

