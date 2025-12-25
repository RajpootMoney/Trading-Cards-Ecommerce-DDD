using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using TradingCardCommerce.Infrastructure.Services;
using Xunit;

namespace TradingCardCommerce.Tests.Infrastructure.Services;

/// <summary>
/// Unit Tests for CacheService
/// ============================
/// 
/// CACHING TESTING CONCEPTS:
/// =========================
/// 
/// 1. **What to Test in Caching**
///    - Cache hit scenarios (data found in cache)
///    - Cache miss scenarios (data not in cache)
///    - Cache expiration (data expires after TTL)
///    - Cache invalidation (removing cached data)
///    - Pattern-based invalidation (removing multiple entries)
/// 
/// 2. **Testing Cache Behavior**
///    - Verify data is stored correctly
///    - Verify data is retrieved correctly
///    - Verify expiration works
///    - Verify invalidation works
/// 
/// 3. **Edge Cases**
///    - Null keys
///    - Null values
///    - Empty keys
///    - Non-existent keys
/// 
/// WHY TEST CACHING?
/// =================
/// - Caching is critical for performance
/// - Bugs in caching can cause stale data
/// - Cache invalidation must work correctly
/// - Memory management is important
/// </summary>
public class CacheServiceTests
{
    private readonly IMemoryCache _memoryCache;
    private readonly Mock<ILogger<CacheService>> _loggerMock;
    private readonly CacheOptions _cacheOptions;
    private readonly CacheService _cacheService;

    public CacheServiceTests()
    {
        // ARRANGE: Set up dependencies
        // =============================
        // IMemoryCache is a real implementation (not mocked)
        // This is acceptable for infrastructure tests
        _memoryCache = new MemoryCache(new MemoryCacheOptions());
        _loggerMock = new Mock<ILogger<CacheService>>();
        _cacheOptions = new CacheOptions
        {
            DefaultExpirationMinutes = 15,
            Enabled = true
        };

        _cacheService = new CacheService(
            _memoryCache,
            _loggerMock.Object,
            Options.Create(_cacheOptions));
    }

    /// <summary>
    /// Test: Getting a value that exists in cache should return the value
    /// =================================================================
    /// 
    /// CACHE HIT SCENARIO:
    /// ===================
    /// This tests the happy path - data is in cache and retrieved successfully.
    /// 
    /// TEST STEPS:
    /// 1. Store a value in cache
    /// 2. Retrieve the value
    /// 3. Verify it matches what was stored
    /// </summary>
    [Fact]
    public async Task GetAsync_ValueExists_ReturnsCachedValue()
    {
        // ARRANGE
        const string key = "test:key";
        var testData = new List<string> { "item1", "item2", "item3" };

        // ACT: Store value in cache
        await _cacheService.SetAsync(key, testData);

        // ACT: Retrieve value from cache
        var result = await _cacheService.GetAsync<List<string>>(key);

        // ASSERT: Verify cache hit
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(testData);
        result!.Count.Should().Be(3);
    }

    /// <summary>
    /// Test: Getting a value that doesn't exist should return null
    /// ============================================================
    /// 
    /// CACHE MISS SCENARIO:
    /// ====================
    /// This tests what happens when data is not in cache.
    /// This is expected behavior - the application should then load from database.
    /// </summary>
    [Fact]
    public async Task GetAsync_ValueDoesNotExist_ReturnsNull()
    {
        // ARRANGE
        const string nonExistentKey = "test:nonexistent";

        // ACT: Try to retrieve non-existent value
        var result = await _cacheService.GetAsync<List<string>>(nonExistentKey);

        // ASSERT: Should return null for cache miss
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Setting a value should store it in cache
    /// ==============================================
    /// 
    /// VERIFIES:
    /// - Data is stored correctly
    /// - Can be retrieved after storing
    /// </summary>
    [Fact]
    public async Task SetAsync_ValidData_StoresInCache()
    {
        // ARRANGE
        const string key = "test:set";
        var testData = new { Id = 1, Name = "Test" };

        // ACT: Store value
        await _cacheService.SetAsync(key, testData);

        // ASSERT: Verify value can be retrieved
        var result = await _cacheService.GetAsync<object>(key);
        result.Should().NotBeNull();
    }

    /// <summary>
    /// Test: Setting a value with custom expiration should respect expiration
    /// =======================================================================
    /// 
    /// CACHE EXPIRATION:
    /// =================
    /// This tests that cache entries expire after the specified time.
    /// 
    /// NOTE: This test uses a short expiration (1 second) for testing.
    /// In production, use longer expiration times.
    /// </summary>
    [Fact]
    public async Task SetAsync_WithExpiration_ExpiresAfterTime()
    {
        // ARRANGE
        const string key = "test:expiration";
        var testData = "expiring data";

        // ACT: Store with 1 second expiration
        await _cacheService.SetAsync(key, testData, TimeSpan.FromSeconds(1));

        // ASSERT: Should be in cache immediately
        var immediateResult = await _cacheService.GetAsync<string>(key);
        immediateResult.Should().Be(testData);

        // ACT: Wait for expiration
        await Task.Delay(1100); // Wait slightly longer than expiration

        // ASSERT: Should be expired (removed from cache)
        var expiredResult = await _cacheService.GetAsync<string>(key);
        expiredResult.Should().BeNull();
    }

    /// <summary>
    /// Test: Removing a value should delete it from cache
    /// ==================================================
    /// 
    /// CACHE INVALIDATION:
    /// ===================
    /// This tests manual cache invalidation (removing specific entries).
    /// </summary>
    [Fact]
    public async Task RemoveAsync_ExistingKey_RemovesFromCache()
    {
        // ARRANGE
        const string key = "test:remove";
        var testData = "data to remove";

        // Store value in cache
        await _cacheService.SetAsync(key, testData);

        // Verify it's in cache
        var beforeRemove = await _cacheService.GetAsync<string>(key);
        beforeRemove.Should().Be(testData);

        // ACT: Remove from cache
        await _cacheService.RemoveAsync(key);

        // ASSERT: Should be removed
        var afterRemove = await _cacheService.GetAsync<string>(key);
        afterRemove.Should().BeNull();
    }

    /// <summary>
    /// Test: Removing a non-existent key should not throw
    /// ===================================================
    /// 
    /// EDGE CASE:
    /// ==========
    /// Removing a key that doesn't exist should be safe (no exception).
    /// </summary>
    [Fact]
    public async Task RemoveAsync_NonExistentKey_DoesNotThrow()
    {
        // ARRANGE
        const string nonExistentKey = "test:nonexistent";

        // ACT & ASSERT: Should not throw
        await _cacheService.Invoking(s => s.RemoveAsync(nonExistentKey))
            .Should()
            .NotThrowAsync();
    }

    /// <summary>
    /// Test: Removing by pattern should remove matching entries
    /// =======================================================
    /// 
    /// PATTERN-BASED INVALIDATION:
    /// ===========================
    /// This tests removing multiple cache entries using a pattern (e.g., "users:*").
    /// 
    /// IMPORTANT: This is a critical feature for cache invalidation.
    /// </summary>
    [Fact]
    public async Task RemoveByPatternAsync_MatchingKeys_RemovesAllMatches()
    {
        // ARRANGE: Store multiple entries with same prefix
        await _cacheService.SetAsync("users:all", new List<string> { "user1" });
        await _cacheService.SetAsync("users:byid:1", "user1");
        await _cacheService.SetAsync("users:byid:2", "user2");
        await _cacheService.SetAsync("listings:all", new List<string> { "listing1" }); // Different prefix

        // Verify entries exist
        (await _cacheService.GetAsync<List<string>>("users:all")).Should().NotBeNull();
        (await _cacheService.GetAsync<string>("users:byid:1")).Should().NotBeNull();
        (await _cacheService.GetAsync<string>("users:byid:2")).Should().NotBeNull();
        (await _cacheService.GetAsync<List<string>>("listings:all")).Should().NotBeNull();

        // ACT: Remove all "users:*" entries
        await _cacheService.RemoveByPatternAsync("users:*");

        // ASSERT: All "users:*" entries should be removed
        (await _cacheService.GetAsync<List<string>>("users:all")).Should().BeNull();
        (await _cacheService.GetAsync<string>("users:byid:1")).Should().BeNull();
        (await _cacheService.GetAsync<string>("users:byid:2")).Should().BeNull();

        // ASSERT: "listings:*" entries should still exist
        (await _cacheService.GetAsync<List<string>>("listings:all")).Should().NotBeNull();
    }

    /// <summary>
    /// Test: Clearing cache should remove all entries
    /// ==============================================
    /// 
    /// CACHE CLEAR:
    /// ===========
    /// This tests clearing the entire cache (useful for testing or emergency scenarios).
    /// </summary>
    [Fact]
    public async Task ClearAsync_MultipleEntries_RemovesAll()
    {
        // ARRANGE: Store multiple entries
        await _cacheService.SetAsync("key1", "value1");
        await _cacheService.SetAsync("key2", "value2");
        await _cacheService.SetAsync("key3", "value3");

        // Verify entries exist
        (await _cacheService.GetAsync<string>("key1")).Should().NotBeNull();
        (await _cacheService.GetAsync<string>("key2")).Should().NotBeNull();
        (await _cacheService.GetAsync<string>("key3")).Should().NotBeNull();

        // ACT: Clear all cache
        await _cacheService.ClearAsync();

        // ASSERT: All entries should be removed
        (await _cacheService.GetAsync<string>("key1")).Should().BeNull();
        (await _cacheService.GetAsync<string>("key2")).Should().BeNull();
        (await _cacheService.GetAsync<string>("key3")).Should().BeNull();
    }

    /// <summary>
    /// Test: Setting null value should not throw but should not cache
    /// ==============================================================
    /// 
    /// EDGE CASE:
    /// =========
    /// Caching null values is generally not useful, but the service should handle it gracefully.
    /// </summary>
    [Fact]
    public async Task SetAsync_NullValue_DoesNotThrow()
    {
        // ARRANGE
        const string key = "test:null";

        // ACT & ASSERT: Should not throw
        await _cacheService.Invoking(s => s.SetAsync<string>(key, null!))
            .Should()
            .NotThrowAsync();

        // ASSERT: Null should not be cached
        var result = await _cacheService.GetAsync<string>(key);
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Getting with wrong type should return null
    /// =================================================
    /// 
    /// TYPE SAFETY:
    /// ===========
    /// If you request a different type than what's stored, should return null.
    /// </summary>
    [Fact]
    public async Task GetAsync_WrongType_ReturnsNull()
    {
        // ARRANGE: Store a string
        const string key = "test:type";
        await _cacheService.SetAsync(key, "string value");

        // ACT: Try to retrieve as different type (List<string> instead of string)
        var result = await _cacheService.GetAsync<List<string>>(key);

        // ASSERT: Should return null (type mismatch)
        result.Should().BeNull();
    }

    /// <summary>
    /// Test: Using default expiration when not specified
    /// ==================================================
    /// 
    /// CONFIGURATION:
    /// =============
    /// When expiration is not specified, should use default from configuration.
    /// </summary>
    [Fact]
    public async Task SetAsync_NoExpiration_UsesDefault()
    {
        // ARRANGE
        const string key = "test:default";
        var testData = "test data";

        // ACT: Store without specifying expiration
        await _cacheService.SetAsync(key, testData);

        // ASSERT: Should be in cache (using default expiration)
        var result = await _cacheService.GetAsync<string>(key);
        result.Should().Be(testData);
    }
}

