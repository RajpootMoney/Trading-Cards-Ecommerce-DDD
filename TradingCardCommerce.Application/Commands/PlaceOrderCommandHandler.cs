using MediatR;
using Microsoft.Extensions.Logging;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Exceptions;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;
using TradingCardCommerce.Domain.ValueObjects;

namespace TradingCardCommerce.Application.Commands;

/// <summary>
/// Command handler for PlaceOrderCommand.
/// This handler orchestrates the order placement process:
/// 1. Validates buyer exists
/// 2. Validates listings exist and are available
/// 3. Checks buyer has sufficient funds
/// 4. Creates order
/// 5. Deducts funds from buyer
/// 6. Reduces listing quantities
/// </summary>
public class PlaceOrderCommandHandler : IRequestHandler<PlaceOrderCommand, OrderDto>
{
    private readonly IOrderRepository _orderRepository;
    private readonly IUserRepository _userRepository;
    private readonly IListingRepository _listingRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<PlaceOrderCommandHandler> _logger;

    public PlaceOrderCommandHandler(
        IOrderRepository orderRepository,
        IUserRepository userRepository,
        IListingRepository listingRepository,
        ICacheService cacheService,
        ILogger<PlaceOrderCommandHandler> logger)
    {
        _orderRepository = orderRepository;
        _userRepository = userRepository;
        _listingRepository = listingRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<OrderDto> Handle(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate request is not null
        // ======================================================
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request), "Place order request cannot be null");
        }

        // RUNTIME ERROR PREVENTION: Validate required fields
        // ===================================================
        if (request.BuyerId == Guid.Empty)
        {
            throw new ArgumentException("Buyer ID is required", nameof(request));
        }
        if (string.IsNullOrWhiteSpace(request.ShippingAddress))
        {
            throw new ArgumentException("Shipping address is required", nameof(request));
        }
        if (request.Items == null)
        {
            throw new ArgumentException("Order items cannot be null", nameof(request));
        }

        _logger.LogInformation(
            "Processing order placement. BuyerId: {BuyerId}, ItemCount: {ItemCount}",
            request.BuyerId,
            request.Items.Count);

        try
        {
            // Validate buyer exists
            var buyer = await _userRepository.GetByIdAsync(request.BuyerId, cancellationToken);
            if (buyer == null)
            {
                _logger.LogWarning("Order placement failed: Buyer not found. BuyerId: {BuyerId}", request.BuyerId);
                throw new EntityNotFoundException("User", request.BuyerId);
            }

            if (request.Items.Count == 0)
            {
                _logger.LogWarning("Order placement failed: Order must contain at least one item. BuyerId: {BuyerId}", request.BuyerId);
                throw new BusinessRuleViolationException("Order must contain at least one item");
            }

        // Validate all listings and calculate total
        var listings = new List<Listing>();
        var totalAmount = Money.Create(0);

        foreach (var itemRequest in request.Items)
        {
                var listing = await _listingRepository.GetByIdAsync(itemRequest.ListingId, cancellationToken);
                if (listing == null)
                {
                    _logger.LogWarning("Order placement failed: Listing not found. ListingId: {ListingId}", itemRequest.ListingId);
                    throw new EntityNotFoundException("Listing", itemRequest.ListingId);
                }

                if (listing.Status != ListingStatus.Active)
                {
                    _logger.LogWarning("Order placement failed: Listing is not active. ListingId: {ListingId}", itemRequest.ListingId);
                    throw new BusinessRuleViolationException($"Listing {itemRequest.ListingId} is not active");
                }

                if (listing.Quantity < itemRequest.Quantity)
                {
                    _logger.LogWarning(
                        "Order placement failed: Insufficient quantity. ListingId: {ListingId}, Requested: {Requested}, Available: {Available}",
                        itemRequest.ListingId,
                        itemRequest.Quantity,
                        listing.Quantity);
                    throw new BusinessRuleViolationException($"Insufficient quantity for listing {itemRequest.ListingId}");
                }

                // RUNTIME ERROR PREVENTION: Validate Price is not null
                // =====================================================
                // If listing.Price is null, accessing it will throw NullReferenceException.
                // This can happen if data is corrupted or entity was created incorrectly.
                if (listing.Price == null)
                {
                    _logger.LogWarning("Order placement failed: Listing has no price. ListingId: {ListingId}", itemRequest.ListingId);
                    throw new BusinessRuleViolationException($"Listing {itemRequest.ListingId} has no price configured");
                }

            listings.Add(listing);
            totalAmount = totalAmount.Add(listing.Price.Multiply(itemRequest.Quantity));
        }

            // Check buyer has sufficient funds
            if (buyer.Balance < totalAmount.Amount)
            {
                _logger.LogWarning(
                    "Order placement failed: Insufficient funds. BuyerId: {BuyerId}, Required: {Required}, Available: {Available}",
                    request.BuyerId,
                    totalAmount.Amount,
                    buyer.Balance);
                throw new BusinessRuleViolationException("Insufficient funds");
            }

        // Create order
        var order = Order.Create(request.BuyerId, request.ShippingAddress);

        // Add items to order
        for (int i = 0; i < request.Items.Count; i++)
        {
            var listing = listings[i];
            var itemRequest = request.Items[i];
            
            // RUNTIME ERROR PREVENTION: Validate Price is not null before adding to order
            // ============================================================================
            // We already validated this above, but double-check for safety.
            // This prevents NullReferenceException if Price somehow became null.
            if (listing.Price == null)
            {
                _logger.LogError("Critical error: Listing Price is null after validation. ListingId: {ListingId}", itemRequest.ListingId);
                throw new InvalidOperationException($"Listing {itemRequest.ListingId} has no price - this should not happen");
            }
            
            order.AddItem(itemRequest.ListingId, itemRequest.Quantity, listing.Price);
        }

        // Confirm order
        order.Confirm();

        // Deduct funds from buyer
        buyer.DeductFunds(totalAmount.Amount);
        await _userRepository.UpdateAsync(buyer, cancellationToken);

        // Reduce listing quantities
        for (int i = 0; i < request.Items.Count; i++)
        {
            var listing = listings[i];
            var itemRequest = request.Items[i];
            listing.ReduceQuantity(itemRequest.Quantity);
            await _listingRepository.UpdateAsync(listing, cancellationToken);
        }

            // Persist order
            await _orderRepository.AddAsync(order, cancellationToken);

            // CACHING BEST PRACTICE: Invalidate Cache After Order Placement
            // ==============================================================
            // When an order is placed:
            // 1. Listing quantities change (listings cache becomes stale)
            // 2. User balance changes (users cache becomes stale)
            // Invalidate both caches to ensure data consistency.
            await _cacheService.RemoveByPatternAsync("listings:*", cancellationToken);
            await _cacheService.RemoveByPatternAsync("users:*", cancellationToken);
            _logger.LogDebug("Invalidated cache patterns: listings:*, users:*");

            // Map to DTO
            // RUNTIME ERROR PREVENTION: Validate value objects are not null
            // ============================================================
            // Order.TotalAmount, OrderItem.UnitPrice, and OrderItem.Subtotal are value objects.
            // They should never be null if order was created correctly, but we check to prevent crashes.
            if (order.TotalAmount == null)
            {
                _logger.LogError("Critical error: Order TotalAmount is null. OrderId: {OrderId}", order.Id);
                throw new InvalidOperationException("Order has no total amount - this should not happen");
            }

            var orderDto = new OrderDto
            {
                Id = order.Id,
                BuyerId = order.BuyerId,
                BuyerName = buyer.FullName,
                Status = order.Status.ToString(),
                TotalAmount = order.TotalAmount.Amount,
                Currency = order.TotalAmount.Currency,
                ShippingAddress = order.ShippingAddress,
                OrderDate = order.OrderDate,
                Items = order.Items.Select(item =>
                {
                    // RUNTIME ERROR PREVENTION: Validate OrderItem value objects
                    if (item.UnitPrice == null || item.Subtotal == null)
                    {
                        _logger.LogError("Critical error: OrderItem has null UnitPrice or Subtotal. ItemId: {ItemId}", item.Id);
                        throw new InvalidOperationException($"Order item {item.Id} has invalid price information");
                    }

                    return new OrderItemDto
                    {
                        Id = item.Id,
                        ListingId = item.ListingId,
                        Quantity = item.Quantity,
                        UnitPrice = item.UnitPrice.Amount,
                        Subtotal = item.Subtotal.Amount
                    };
                }).ToList()
            };

            _logger.LogInformation(
                "Order placed successfully. OrderId: {OrderId}, BuyerId: {BuyerId}, TotalAmount: {TotalAmount}",
                order.Id,
                request.BuyerId,
                totalAmount.Amount);

            return orderDto;
        }
        catch (EntityNotFoundException)
        {
            // Re-throw entity not found exceptions as-is
            throw;
        }
        catch (BusinessRuleViolationException)
        {
            // Re-throw business rule violations as-is
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error placing order. BuyerId: {BuyerId}",
                request.BuyerId);
            throw;
        }
    }
}

