using MediatR;
using Microsoft.Extensions.Logging;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Repositories;

namespace TradingCardCommerce.Application.Queries;

/// <summary>
/// Query handler for GetAllTradingCardsQuery.
/// 
/// CACHING BEST PRACTICE: Trading cards are perfect for caching
/// ===========================================================
/// Trading cards are reference data that:
/// - Rarely changes (new cards added infrequently)
/// - Frequently accessed (browsing, searching)
/// - Expensive to query (may have complex relationships)
/// 
/// We use a longer cache expiration (1 hour) since trading cards change rarely.
/// </summary>
public class GetAllTradingCardsQueryHandler : IRequestHandler<GetAllTradingCardsQuery, IEnumerable<TradingCardDto>>
{
    private readonly ITradingCardRepository _tradingCardRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<GetAllTradingCardsQueryHandler> _logger;
    private const string CacheKey = "tradingcards:all";

    public GetAllTradingCardsQueryHandler(
        ITradingCardRepository tradingCardRepository,
        ICacheService cacheService,
        ILogger<GetAllTradingCardsQueryHandler> logger)
    {
        _tradingCardRepository = tradingCardRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<IEnumerable<TradingCardDto>> Handle(GetAllTradingCardsQuery request, CancellationToken cancellationToken)
    {
        // CACHING BEST PRACTICE: Cache-Aside Pattern - Check Cache First
        // ===============================================================
        var cachedCards = await _cacheService.GetAsync<List<TradingCardDto>>(CacheKey, cancellationToken);
        if (cachedCards != null)
        {
            _logger.LogDebug("Cache hit for {CacheKey} - returning {Count} trading cards from cache", 
                CacheKey, cachedCards.Count);
            return cachedCards;
        }

        // Cache miss - load from database
        _logger.LogDebug("Cache miss for {CacheKey} - loading from database", CacheKey);

        // LINQ BEST PRACTICE:
        // Load entities from repository, then project to DTOs
        // This maintains layer separation (repository doesn't know about DTOs)
        var cards = await _tradingCardRepository.GetAllAsync(cancellationToken);

        // RUNTIME ERROR PREVENTION: Handle null cards collection
        // ======================================================
        if (cards == null)
        {
            return Enumerable.Empty<TradingCardDto>();
        }

        // LINQ BEST PRACTICE: Use Select() for projection
        // Materialize to list for caching
        var cardDtos = cards
            .Where(card => card != null) // Filter out any null cards
            .Select(card => new TradingCardDto
            {
                Id = card.Id,
                Name = card.Name ?? string.Empty,
                SetName = card.SetName ?? string.Empty,
                CardNumber = card.CardNumber ?? string.Empty,
                Rarity = card.Rarity ?? string.Empty,
                CardType = card.CardType ?? string.Empty,
                Description = card.Description ?? string.Empty,
                ImageUrl = card.ImageUrl ?? string.Empty
            })
            .ToList(); // Materialize for caching

        // CACHING BEST PRACTICE: Store in Cache with Longer Expiration
        // ============================================================
        // Trading cards change rarely, so use longer expiration (1 hour)
        await _cacheService.SetAsync(CacheKey, cardDtos, TimeSpan.FromHours(1), cancellationToken);
        
        _logger.LogInformation("Loaded {Count} trading cards from database and cached for 1 hour", cardDtos.Count);
        
        return cardDtos;
    }
}

