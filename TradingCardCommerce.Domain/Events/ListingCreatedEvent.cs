using TradingCardCommerce.Domain.Common;

namespace TradingCardCommerce.Domain.Events;

/// <summary>
/// Domain event raised when a new listing is created.
/// This event might trigger: notifications to interested buyers, search index updates, etc.
/// </summary>
public class ListingCreatedEvent : DomainEvent
{
    /// <summary>
    /// ID of the listing that was created.
    /// </summary>
    public Guid ListingId { get; }

    /// <summary>
    /// ID of the seller.
    /// </summary>
    public Guid SellerId { get; }

    /// <summary>
    /// ID of the trading card being listed.
    /// </summary>
    public Guid TradingCardId { get; }

    public ListingCreatedEvent(Guid listingId, Guid sellerId, Guid tradingCardId)
    {
        ListingId = listingId;
        SellerId = sellerId;
        TradingCardId = tradingCardId;
    }
}

