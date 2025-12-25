using MediatR;
using Microsoft.Extensions.Logging;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Repositories;

namespace TradingCardCommerce.Application.Queries;

/// <summary>
/// Query handler for GetAllListingsQuery.
/// This handler optimizes queries by loading all related data in batches
/// to avoid the N+1 query problem.
/// 
/// CACHING BEST PRACTICE: Listings Cache with Shorter Expiration
/// ==============================================================
/// Listings change more frequently than users or trading cards:
/// - New listings are created frequently
/// - Listing quantities change when orders are placed
/// - Listings can be updated or removed
/// 
/// Therefore, we use a shorter cache expiration (5 minutes) to balance
/// performance with data freshness.
/// </summary>
public class GetAllListingsQueryHandler : IRequestHandler<GetAllListingsQuery, IEnumerable<ListingDto>>
{
    private readonly IListingRepository _listingRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITradingCardRepository _tradingCardRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<GetAllListingsQueryHandler> _logger;
    private const string CacheKey = "listings:all";

    public GetAllListingsQueryHandler(
        IListingRepository listingRepository,
        IUserRepository userRepository,
        ITradingCardRepository tradingCardRepository,
        ICacheService cacheService,
        ILogger<GetAllListingsQueryHandler> logger)
    {
        _listingRepository = listingRepository;
        _userRepository = userRepository;
        _tradingCardRepository = tradingCardRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<IEnumerable<ListingDto>> Handle(GetAllListingsQuery request, CancellationToken cancellationToken)
    {
        // CACHING BEST PRACTICE: Cache-Aside Pattern - Check Cache First
        // ===============================================================
        var cachedListings = await _cacheService.GetAsync<List<ListingDto>>(CacheKey, cancellationToken);
        if (cachedListings != null)
        {
            _logger.LogDebug("Cache hit for {CacheKey} - returning {Count} listings from cache", 
                CacheKey, cachedListings.Count);
            return cachedListings;
        }

        // Cache miss - load from database
        _logger.LogInformation("Cache miss for {CacheKey} - retrieving all listings from database", CacheKey);

        try
        {
            // LINQ BEST PRACTICE: Check before materializing
            // Materialize query only when we know we need the data
            var listings = await _listingRepository.GetAllAsync(cancellationToken);
            
            // LINQ BEST PRACTICE: Use Any() before materializing to avoid unnecessary work
            // Any() is more efficient than Count() > 0 for existence checks
            if (!listings.Any())
            {
                _logger.LogInformation("No listings found");
                return Enumerable.Empty<ListingDto>();
            }

            // LINQ BEST PRACTICE: Materialize once, reuse multiple times
            // Since we'll enumerate listings multiple times, materialize to list
            var listingsList = listings.ToList();

            // LINQ BEST PRACTICE: Use Distinct() to get unique values
            // This prevents loading duplicate sellers/trading cards
            var sellerIds = listingsList
                .Select(l => l.SellerId)
                .Distinct() // Remove duplicates - more efficient
                .ToList();
            var tradingCardIds = listingsList
                .Select(l => l.TradingCardId)
                .Distinct() // Remove duplicates
                .ToList();

            // LINQ BEST PRACTICE: Batch load related data to avoid N+1 queries
            // Instead of loading sellers one-by-one in a loop, load all at once
            // This reduces database round trips from N+1 to 2 (sellers + trading cards)
            var sellersTask = Task.WhenAll(
                sellerIds.Select(id => _userRepository.GetByIdAsync(id, cancellationToken)));
            var tradingCardsTask = Task.WhenAll(
                tradingCardIds.Select(id => _tradingCardRepository.GetByIdAsync(id, cancellationToken)));

            await Task.WhenAll(sellersTask, tradingCardsTask);

            // LINQ BEST PRACTICE: 
            // 1. Filter nulls with Where() before ToDictionary()
            // 2. Use ToDictionary() for O(1) lookups (better than FirstOrDefault in loop)
            // 3. Null-forgiving operator (!) is safe here because we filtered nulls
            var sellers = (await sellersTask)
                .Where(s => s != null) // Filter nulls
                .ToDictionary(s => s!.Id); // O(1) lookup by ID
            var tradingCards = (await tradingCardsTask)
                .Where(tc => tc != null)
                .ToDictionary(tc => tc!.Id);

            // LINQ BEST PRACTICE: Use Select() for projection (mapping)
            // Select() is efficient and creates a new collection without modifying original
            // Materialize with ToList() since we need the result as a list
            var result = listingsList.Select(listing =>
            {
                sellers.TryGetValue(listing.SellerId, out var seller);
                tradingCards.TryGetValue(listing.TradingCardId, out var tradingCard);

                return new ListingDto
                {
                    Id = listing.Id,
                    SellerId = listing.SellerId,
                    SellerName = seller?.FullName ?? "Unknown",
                    TradingCardId = listing.TradingCardId,
                    TradingCardName = tradingCard?.Name ?? "Unknown",
                    Price = listing.Price?.Amount ?? 0,
                    Currency = listing.Price?.Currency ?? "USD",
                    Condition = listing.Condition?.Grade ?? "Unknown",
                    Quantity = listing.Quantity,
                    Status = listing.Status.ToString(),
                    Description = listing.Description,
                    ListedAt = listing.ListedAt
                };
            }).ToList();

            // CACHING BEST PRACTICE: Store in Cache with Shorter Expiration
            // ============================================================
            // Listings change frequently, so use shorter expiration (5 minutes)
            await _cacheService.SetAsync(CacheKey, result, TimeSpan.FromMinutes(5), cancellationToken);

            _logger.LogInformation("Retrieved {Count} listings from database and cached for 5 minutes", result.Count);
            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error retrieving listings");
            throw;
        }
    }
}

