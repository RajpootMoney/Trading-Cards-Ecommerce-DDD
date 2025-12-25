namespace TradingCardCommerce.Application.Services;

/// <summary>
/// Cache service interface for application-level caching.
/// 
/// CACHING BEST PRACTICES: Cache Service Interface
/// ===============================================
/// This interface abstracts caching operations, allowing us to:
/// 1. Switch between different cache implementations (in-memory, Redis, etc.)
/// 2. Test caching logic independently
/// 3. Apply consistent caching patterns across the application
/// 
/// Cache-Aside Pattern:
/// ====================
/// The cache-aside pattern (also called lazy loading) is the most common caching pattern:
/// 1. Check cache first
/// 2. If cache miss, load from data source
/// 3. Store in cache for future requests
/// 4. Return data
/// 
/// Benefits:
/// - Reduces database load
/// - Improves response times
/// - Scales horizontally (with distributed cache)
/// 
/// When to Use:
/// - Frequently accessed, rarely changed data
/// - Expensive queries (complex joins, aggregations)
/// - Data that doesn't need to be real-time
/// </summary>
public interface ICacheService
{
    /// <summary>
    /// Gets a value from cache, or returns default if not found.
    /// </summary>
    /// <typeparam name="T">Type of the cached value</typeparam>
    /// <param name="key">Cache key</param>
    /// <returns>Cached value or default(T) if not found</returns>
    T? Get<T>(string key) where T : class;

    /// <summary>
    /// Gets a value from cache asynchronously, or returns default if not found.
    /// </summary>
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Sets a value in cache with expiration.
    /// </summary>
    /// <typeparam name="T">Type of the value to cache</typeparam>
    /// <param name="key">Cache key</param>
    /// <param name="value">Value to cache</param>
    /// <param name="expiration">Time until expiration (null = use default)</param>
    void Set<T>(string key, T value, TimeSpan? expiration = null) where T : class;

    /// <summary>
    /// Sets a value in cache asynchronously with expiration.
    /// </summary>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class;

    /// <summary>
    /// Removes a value from cache.
    /// </summary>
    /// <param name="key">Cache key</param>
    void Remove(string key);

    /// <summary>
    /// Removes a value from cache asynchronously.
    /// </summary>
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes all cache entries matching a pattern (e.g., "users:*").
    /// Useful for cache invalidation when related data changes.
    /// </summary>
    /// <param name="pattern">Pattern to match (supports wildcards)</param>
    void RemoveByPattern(string pattern);

    /// <summary>
    /// Removes all cache entries matching a pattern asynchronously.
    /// </summary>
    Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default);

    /// <summary>
    /// Clears all cache entries.
    /// Use with caution - only for testing or emergency scenarios.
    /// </summary>
    void Clear();

    /// <summary>
    /// Clears all cache entries asynchronously.
    /// </summary>
    Task ClearAsync(CancellationToken cancellationToken = default);
}

