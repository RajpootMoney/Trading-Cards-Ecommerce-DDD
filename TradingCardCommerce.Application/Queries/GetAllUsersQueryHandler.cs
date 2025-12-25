using MediatR;
using Microsoft.Extensions.Logging;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Repositories;

namespace TradingCardCommerce.Application.Queries;

/// <summary>
/// Query handler for GetAllUsersQuery.
/// Query handlers are responsible for retrieving and mapping data.
/// They're typically simpler than command handlers since they don't change state.
/// 
/// CACHING BEST PRACTICE: Cache-Aside Pattern Implementation
/// =========================================================
/// This handler implements the cache-aside pattern:
/// 1. Check cache first (fast path)
/// 2. If cache miss, load from database (slow path)
/// 3. Store in cache for future requests
/// 4. Return data
/// 
/// Benefits:
/// - Reduces database load (especially for frequently accessed data)
/// - Improves response times (cache hits are much faster)
/// - Better scalability (fewer database queries)
/// 
/// When to Cache:
/// - Frequently accessed data (e.g., user lists, product catalogs)
/// - Expensive queries (complex joins, aggregations)
/// - Data that doesn't change frequently
/// 
/// When NOT to Cache:
/// - Real-time data (e.g., current stock prices, live chat)
/// - User-specific sensitive data (unless properly secured)
/// - Data that changes very frequently
/// </summary>
public class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, IEnumerable<UserDto>>
{
    private readonly IUserRepository _userRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<GetAllUsersQueryHandler> _logger;
    private const string CacheKey = "users:all";

    public GetAllUsersQueryHandler(
        IUserRepository userRepository,
        ICacheService cacheService,
        ILogger<GetAllUsersQueryHandler> logger)
    {
        _userRepository = userRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<IEnumerable<UserDto>> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        // CACHING BEST PRACTICE: Cache-Aside Pattern - Step 1: Check Cache
        // =================================================================
        // First, check if data is in cache (cache hit = fast path)
        var cachedUsers = await _cacheService.GetAsync<List<UserDto>>(CacheKey, cancellationToken);
        if (cachedUsers != null)
        {
            _logger.LogDebug("Cache hit for {CacheKey} - returning {Count} users from cache", 
                CacheKey, cachedUsers.Count);
            return cachedUsers;
        }

        // CACHING BEST PRACTICE: Cache-Aside Pattern - Step 2: Cache Miss - Load from Database
        // ======================================================================================
        // Cache miss - load from database (slow path)
        _logger.LogDebug("Cache miss for {CacheKey} - loading from database", CacheKey);

        // LINQ BEST PRACTICE: 
        // Current approach: Load full entities, then project to DTOs (works but not optimal)
        // Better approach: Project directly in database query (see note below)
        // 
        // Note: For true optimization, we could project in repository:
        // return await _context.Users.Select(u => new UserDto { ... }).ToListAsync();
        // But this requires repository to know about DTOs (violates layer separation)
        // Current approach is acceptable for DDD - repository returns domain entities
        
        var users = await _userRepository.GetAllAsync(cancellationToken);

        // RUNTIME ERROR PREVENTION: Handle null users collection
        // ======================================================
        if (users == null)
        {
            return Enumerable.Empty<UserDto>();
        }

        // LINQ BEST PRACTICE: Use Select() for projection (mapping entities to DTOs)
        // Materialize to list for caching (cache requires concrete collection)
        var userDtos = users
            .Where(user => user != null) // Filter out any null users
            .Select(user => new UserDto
            {
                Id = user.Id,
                Username = user.Username ?? string.Empty,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName ?? string.Empty,
                Balance = user.Balance,
                SellerRating = user.SellerRating,
                RatingCount = user.RatingCount,
                CreatedAt = user.CreatedAt
            })
            .ToList(); // Materialize for caching

        // CACHING BEST PRACTICE: Cache-Aside Pattern - Step 3: Store in Cache
        // ====================================================================
        // Store in cache for future requests (15 minutes expiration - users don't change frequently)
        // Use shorter expiration for frequently changing data
        await _cacheService.SetAsync(CacheKey, userDtos, TimeSpan.FromMinutes(15), cancellationToken);
        
        _logger.LogInformation("Loaded {Count} users from database and cached for 15 minutes", userDtos.Count);
        
        return userDtos;
    }
}

