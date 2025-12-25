# Caching Implementation Guide

This document explains the comprehensive caching implementation in the Trading Card Commerce application, following enterprise best practices.

## 📋 Table of Contents

1. [Overview](#overview)
2. [Caching Strategies](#caching-strategies)
3. [Implementation Details](#implementation-details)
4. [Cache Invalidation](#cache-invalidation)
5. [Configuration](#configuration)
6. [Best Practices](#best-practices)

---

## Overview

### What is Caching?

Caching is a technique that stores frequently accessed data in fast storage (memory) to reduce:
- **Database Load**: Fewer queries to the database
- **Response Times**: Faster data retrieval
- **Server Resources**: Less CPU and I/O usage
- **Cost**: Reduced infrastructure costs

### Why Caching Matters

In enterprise applications, caching is essential for:
1. **Performance**: Sub-millisecond response times for cached data
2. **Scalability**: Handle more requests with same resources
3. **User Experience**: Faster page loads and API responses
4. **Cost Efficiency**: Reduce database load and infrastructure costs

---

## Caching Strategies

### 1. Application-Level Caching (In-Memory Cache)

**Implementation**: `ICacheService` with `IMemoryCache`

**What is Cached**:
- **Users List** (`users:all`) - 15 minutes expiration
- **Trading Cards List** (`tradingcards:all`) - 1 hour expiration
- **Listings List** (`listings:all`) - 5 minutes expiration

**Cache-Aside Pattern**:
```
1. Check cache first (cache hit = fast path)
2. If cache miss, load from database (slow path)
3. Store in cache for future requests
4. Return data
```

**Benefits**:
- ✅ Fast lookups (O(1) time complexity)
- ✅ Reduces database queries
- ✅ Thread-safe (built into ASP.NET Core)
- ✅ Automatic memory management

**Limitations**:
- ❌ Single-server only (not shared across servers)
- ❌ Lost on application restart
- ❌ Memory constraints for large datasets

**When to Use**:
- Single-server deployments
- Development and testing
- Small to medium datasets
- Data that doesn't need to be shared across servers

---

### 2. HTTP Response Caching

**Implementation**: `ResponseCachingMiddleware`

**What is Cached**:
- GET request responses (public endpoints only)
- Browser/CDN/Proxy caching

**HTTP Cache Headers**:
- `Cache-Control: public, max-age=300` (5 minutes)
- `ETag: "abc123"` (entity tag for validation)
- `Last-Modified: Wed, 21 Oct 2015 07:28:00 GMT`
- `Vary: Accept-Encoding` (vary by content encoding)

**Cache Validation**:
- Client sends `If-None-Match: "abc123"` header
- Server returns `304 Not Modified` if content unchanged
- Saves bandwidth and improves performance

**Benefits**:
- ✅ Browser caching (reduces server requests)
- ✅ CDN caching (geographic distribution)
- ✅ Proxy caching (shared across users)
- ✅ Bandwidth savings (304 Not Modified responses)

**When to Use**:
- ✅ GET requests (idempotent, safe)
- ✅ Public data (not user-specific)
- ✅ Static or semi-static content
- ✅ API responses that don't change frequently

**When NOT to Use**:
- ❌ POST/PUT/DELETE requests
- ❌ User-specific data (unless properly keyed)
- ❌ Real-time data
- ❌ Sensitive data

---

## Implementation Details

### Cache Service Interface

```csharp
public interface ICacheService
{
    T? Get<T>(string key) where T : class;
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default) where T : class;
    void Set<T>(string key, T value, TimeSpan? expiration = null) where T : class;
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) where T : class;
    void Remove(string key);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    void RemoveByPattern(string pattern);
    Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default);
    void Clear();
    Task ClearAsync(CancellationToken cancellationToken = default);
}
```

### Cache Key Naming Convention

Use hierarchical keys: `"entity:operation:id"` or `"entity:operation:filter"`

**Examples**:
- `"users:all"` - All users
- `"users:byid:123"` - User by ID (future implementation)
- `"listings:all"` - All listings
- `"listings:byseller:456"` - Listings by seller (future implementation)
- `"tradingcards:all"` - All trading cards

**Benefits**:
- Easy to identify cache entries
- Pattern-based invalidation (`"users:*"`)
- Clear organization

---

## Cache Invalidation

### Why Cache Invalidation is Critical

When data changes, cached data becomes **stale** (outdated). Cache invalidation ensures users see fresh data.

### Invalidation Strategy

**Pattern-Based Invalidation**:
- When a user is created/updated: Invalidate `"users:*"`
- When a listing is created/updated: Invalidate `"listings:*"`
- When an order is placed: Invalidate both `"listings:*"` and `"users:*"`

**Implementation Locations**:

1. **CreateUserCommandHandler**:
   ```csharp
   await _cacheService.RemoveByPatternAsync("users:*", cancellationToken);
   ```

2. **CreateListingCommandHandler**:
   ```csharp
   await _cacheService.RemoveByPatternAsync("listings:*", cancellationToken);
   ```

3. **PlaceOrderCommandHandler**:
   ```csharp
   await _cacheService.RemoveByPatternAsync("listings:*", cancellationToken);
   await _cacheService.RemoveByPatternAsync("users:*", cancellationToken);
   ```

### Cache Expiration Times

| Data Type | Expiration | Reason |
|-----------|------------|--------|
| Trading Cards | 1 hour | Rarely changes (reference data) |
| Users | 15 minutes | Moderately changes |
| Listings | 5 minutes | Frequently changes (new listings, quantity updates) |

**Best Practice**: Use shorter expiration for frequently changing data, longer for stable data.

---

## Configuration

### appsettings.json

```json
{
  "Caching": {
    "Enabled": true,
    "DefaultExpirationMinutes": 15
  }
}
```

### Configuration Options

- **Enabled**: Enable/disable caching globally (useful for testing)
- **DefaultExpirationMinutes**: Default expiration time if not specified

### Dependency Injection

```csharp
// Register IMemoryCache
services.AddMemoryCache(options =>
{
    options.SizeLimit = 1024; // Maximum cache entries
});

// Register cache service
services.Configure<CacheOptions>(...);
services.AddSingleton<ICacheService, CacheService>();
```

---

## Best Practices

### ✅ DO

1. **Cache Frequently Accessed Data**
   - User lists, product catalogs, reference data
   - Expensive queries (complex joins, aggregations)

2. **Use Appropriate Expiration Times**
   - Short TTL for frequently changing data
   - Long TTL for stable reference data

3. **Invalidate Cache on Writes**
   - Always invalidate related caches when data changes
   - Use pattern-based invalidation for related data

4. **Monitor Cache Performance**
   - Track cache hit/miss ratios
   - Log cache operations for debugging
   - Monitor memory usage

5. **Use Hierarchical Cache Keys**
   - `"entity:operation:id"` format
   - Enables pattern-based invalidation

### ❌ DON'T

1. **Don't Cache Sensitive Data**
   - User passwords, authentication tokens
   - Personal information (unless properly secured)

2. **Don't Cache Real-Time Data**
   - Stock prices, live chat messages
   - Data that must be current

3. **Don't Cache User-Specific Data in Shared Cache**
   - Unless properly keyed (e.g., `"user:123:profile"`)

4. **Don't Forget to Invalidate**
   - Stale data leads to incorrect results
   - Always invalidate on writes

5. **Don't Over-Cache**
   - Caching everything wastes memory
   - Cache only frequently accessed data

---

## Future Enhancements

### Distributed Caching (Redis)

For multi-server deployments, consider Redis:

**Benefits**:
- ✅ Shared cache across servers
- ✅ Persistence (survives restarts)
- ✅ Advanced features (pub/sub, transactions)
- ✅ Better scalability

**Implementation**:
```csharp
services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = "localhost:6379";
});
```

### Cache Warming

Pre-populate cache on application startup:
- Load frequently accessed data
- Reduces initial cache misses
- Improves cold start performance

### Cache Statistics

Track cache performance:
- Hit/miss ratios
- Average response times
- Memory usage
- Eviction rates

---

## Summary

The caching implementation provides:

1. ✅ **In-Memory Caching** for application-level data
2. ✅ **HTTP Response Caching** for browser/CDN caching
3. ✅ **Cache-Aside Pattern** for optimal performance
4. ✅ **Cache Invalidation** to prevent stale data
5. ✅ **Configurable Expiration** times per data type
6. ✅ **Comprehensive Comments** explaining concepts

This implementation follows enterprise best practices and significantly improves application performance and scalability.

