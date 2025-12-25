using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Queries;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;
using Xunit;

namespace TradingCardCommerce.Tests.Application.Queries;

/// <summary>
/// Unit Tests for GetAllUsersQueryHandler with Caching
/// ===================================================
/// 
/// CACHING INTEGRATION TESTS:
/// ==========================
/// 
/// These tests verify that the query handler correctly:
/// 1. Checks cache first (cache-aside pattern)
/// 2. Returns cached data on cache hit (fast path)
/// 3. Loads from database on cache miss (slow path)
/// 4. Stores data in cache after loading from database
/// 
/// WHY TEST CACHING IN QUERY HANDLERS?
/// ===================================
/// - Caching is critical for performance
/// - Cache hits should be fast (no database query)
/// - Cache misses should load from database and cache
/// - Ensures cache-aside pattern is implemented correctly
/// </summary>
public class GetAllUsersQueryHandlerCacheTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<ICacheService> _cacheServiceMock;
    private readonly Mock<ILogger<GetAllUsersQueryHandler>> _loggerMock;
    private readonly GetAllUsersQueryHandler _handler;

    public GetAllUsersQueryHandlerCacheTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _cacheServiceMock = new Mock<ICacheService>();
        _loggerMock = new Mock<ILogger<GetAllUsersQueryHandler>>();
        _handler = new GetAllUsersQueryHandler(
            _userRepositoryMock.Object,
            _cacheServiceMock.Object,
            _loggerMock.Object);
    }

    /// <summary>
    /// Test: Cache hit should return cached data without querying database
    /// ===================================================================
    /// 
    /// CACHE HIT SCENARIO:
    /// ===================
    /// When data is in cache, the handler should:
    /// 1. Check cache first
    /// 2. Return cached data immediately
    /// 3. NOT query the database (performance optimization)
    /// 
    /// This is the fast path - should be very fast.
    /// </summary>
    [Fact]
    public async Task Handle_CacheHit_ReturnsCachedDataWithoutDatabaseQuery()
    {
        // ARRANGE: Set up cached data
        var cachedUsers = new List<UserDto>
        {
            new UserDto { Id = Guid.NewGuid(), Username = "user1", Email = "user1@example.com" },
            new UserDto { Id = Guid.NewGuid(), Username = "user2", Email = "user2@example.com" }
        };

        // MOCK SETUP: Cache returns data (cache hit)
        _cacheServiceMock
            .Setup(c => c.GetAsync<List<UserDto>>("users:all", It.IsAny<CancellationToken>()))
            .ReturnsAsync(cachedUsers);

        var query = new GetAllUsersQuery();

        // ACT: Execute query handler
        var result = await _handler.Handle(query, CancellationToken.None);

        // ASSERT: Should return cached data
        result.Should().NotBeNull();
        result.Should().BeEquivalentTo(cachedUsers);
        result.Count().Should().Be(2);

        // VERIFY: Cache was checked
        _cacheServiceMock.Verify(
            c => c.GetAsync<List<UserDto>>("users:all", It.IsAny<CancellationToken>()),
            Times.Once,
            "Cache should be checked first");

        // VERIFY: Database was NOT queried (cache hit = no database query)
        _userRepositoryMock.Verify(
            r => r.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Never,
            "Database should not be queried on cache hit");
    }

    /// <summary>
    /// Test: Cache miss should load from database and store in cache
    /// =============================================================
    /// 
    /// CACHE MISS SCENARIO:
    /// ====================
    /// When data is NOT in cache, the handler should:
    /// 1. Check cache first (cache miss)
    /// 2. Load from database (slow path)
    /// 3. Store in cache for future requests
    /// 4. Return data
    /// 
    /// This is the slow path - but subsequent requests will be fast (cache hit).
    /// </summary>
    [Fact]
    public async Task Handle_CacheMiss_LoadsFromDatabaseAndStoresInCache()
    {
        // ARRANGE: Set up database data
        var domainUsers = new List<User>
        {
            User.Create("user1", "user1@example.com", "User One", "hashedpassword", "Buyer"),
            User.Create("user2", "user2@example.com", "User Two", "hashedpassword", "Seller")
        };

        // MOCK SETUP: Cache returns null (cache miss)
        _cacheServiceMock
            .Setup(c => c.GetAsync<List<UserDto>>("users:all", It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<UserDto>?)null);

        // MOCK SETUP: Repository returns domain users
        _userRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(domainUsers);

        // MOCK SETUP: Cache.SetAsync should be called
        _cacheServiceMock
            .Setup(c => c.SetAsync("users:all", It.IsAny<List<UserDto>>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var query = new GetAllUsersQuery();

        // ACT: Execute query handler
        var result = await _handler.Handle(query, CancellationToken.None);

        // ASSERT: Should return data from database
        result.Should().NotBeNull();
        result.Count().Should().Be(2);

        // VERIFY: Cache was checked first
        _cacheServiceMock.Verify(
            c => c.GetAsync<List<UserDto>>("users:all", It.IsAny<CancellationToken>()),
            Times.Once,
            "Cache should be checked first");

        // VERIFY: Database was queried (cache miss = database query)
        _userRepositoryMock.Verify(
            r => r.GetAllAsync(It.IsAny<CancellationToken>()),
            Times.Once,
            "Database should be queried on cache miss");

        // VERIFY: Data was stored in cache
        _cacheServiceMock.Verify(
            c => c.SetAsync("users:all", It.IsAny<List<UserDto>>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Once,
            "Data should be stored in cache after loading from database");
    }

    /// <summary>
    /// Test: Empty database should return empty list and cache empty list
    /// ===================================================================
    /// 
    /// EDGE CASE:
    /// ==========
    /// When database is empty, should:
    /// 1. Return empty list
    /// 2. Cache empty list (prevents repeated database queries)
    /// </summary>
    [Fact]
    public async Task Handle_EmptyDatabase_ReturnsEmptyListAndCachesIt()
    {
        // ARRANGE: Empty database
        _cacheServiceMock
            .Setup(c => c.GetAsync<List<UserDto>>("users:all", It.IsAny<CancellationToken>()))
            .ReturnsAsync((List<UserDto>?)null);

        _userRepositoryMock
            .Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<User>()); // Empty list

        _cacheServiceMock
            .Setup(c => c.SetAsync("users:all", It.IsAny<List<UserDto>>(), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var query = new GetAllUsersQuery();

        // ACT
        var result = await _handler.Handle(query, CancellationToken.None);

        // ASSERT: Should return empty list
        result.Should().NotBeNull();
        result.Should().BeEmpty();

        // VERIFY: Empty list was cached
        _cacheServiceMock.Verify(
            c => c.SetAsync("users:all", It.Is<List<UserDto>>(list => list.Count == 0), It.IsAny<TimeSpan>(), It.IsAny<CancellationToken>()),
            Times.Once,
            "Empty list should be cached to prevent repeated database queries");
    }
}

