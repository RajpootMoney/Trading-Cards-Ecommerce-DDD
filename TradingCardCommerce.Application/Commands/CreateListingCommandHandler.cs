using MediatR;
using Microsoft.Extensions.Logging;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;
using TradingCardCommerce.Domain.ValueObjects;

namespace TradingCardCommerce.Application.Commands;

/// <summary>
/// Command handler for CreateListingCommand.
/// 
/// CACHING BEST PRACTICE: Cache Invalidation on Listing Creation
/// ===============================================================
/// When a new listing is created, we invalidate the "listings:all" cache
/// to ensure users see the new listing immediately.
/// </summary>
public class CreateListingCommandHandler : IRequestHandler<CreateListingCommand, ListingDto>
{
    private readonly IListingRepository _listingRepository;
    private readonly IUserRepository _userRepository;
    private readonly ITradingCardRepository _tradingCardRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<CreateListingCommandHandler> _logger;

    public CreateListingCommandHandler(
        IListingRepository listingRepository,
        IUserRepository userRepository,
        ITradingCardRepository tradingCardRepository,
        ICacheService cacheService,
        ILogger<CreateListingCommandHandler> logger)
    {
        _listingRepository = listingRepository;
        _userRepository = userRepository;
        _tradingCardRepository = tradingCardRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<ListingDto> Handle(CreateListingCommand request, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate request is not null
        // ======================================================
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request), "Create listing request cannot be null");
        }

        // RUNTIME ERROR PREVENTION: Validate required fields
        // ===================================================
        if (request.SellerId == Guid.Empty)
        {
            throw new ArgumentException("Seller ID is required", nameof(request));
        }
        if (request.TradingCardId == Guid.Empty)
        {
            throw new ArgumentException("Trading card ID is required", nameof(request));
        }
        if (request.Quantity <= 0)
        {
            throw new ArgumentException("Quantity must be greater than zero", nameof(request));
        }

        // Validate seller exists
        var seller = await _userRepository.GetByIdAsync(request.SellerId, cancellationToken);
        if (seller == null)
            throw new InvalidOperationException($"Seller with ID {request.SellerId} not found");

        // Validate trading card exists
        var tradingCard = await _tradingCardRepository.GetByIdAsync(request.TradingCardId, cancellationToken);
        if (tradingCard == null)
            throw new InvalidOperationException($"Trading card with ID {request.TradingCardId} not found");

        // Create value objects
        var price = Money.Create(request.Price, request.Currency);
        var condition = CardCondition.Create(request.Condition);

        // Create domain entity
        var listing = Listing.Create(
            request.SellerId,
            request.TradingCardId,
            price,
            condition,
            request.Quantity,
            request.Description);

        // Persist the entity
        await _listingRepository.AddAsync(listing, cancellationToken);

        // CACHING BEST PRACTICE: Invalidate Cache After Listing Creation
        // ===============================================================
        // When a new listing is created, invalidate the listings cache
        // so users see the new listing immediately.
        await _cacheService.RemoveByPatternAsync("listings:*", cancellationToken);
        _logger.LogDebug("Invalidated cache pattern: listings:*");

        // Map to DTO
        // RUNTIME ERROR PREVENTION: Validate value objects are not null
        // ============================================================
        // listing.Price and listing.Condition are value objects that should never be null,
        // but we check to prevent NullReferenceException if data is corrupted.
        if (listing.Price == null)
        {
            throw new InvalidOperationException("Listing has no price - this should not happen");
        }
        if (listing.Condition == null)
        {
            throw new InvalidOperationException("Listing has no condition - this should not happen");
        }

        return new ListingDto
        {
            Id = listing.Id,
            SellerId = listing.SellerId,
            SellerName = seller?.FullName ?? "Unknown",
            TradingCardId = listing.TradingCardId,
            TradingCardName = tradingCard?.Name ?? "Unknown",
            Price = listing.Price.Amount,
            Currency = listing.Price.Currency,
            Condition = listing.Condition.Grade,
            Quantity = listing.Quantity,
            Status = listing.Status.ToString(),
            Description = listing.Description ?? string.Empty,
            ListedAt = listing.ListedAt
        };
    }
}

