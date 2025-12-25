using TradingCardCommerce.Domain.Common;

namespace TradingCardCommerce.Domain.Events;

/// <summary>
/// Domain event raised when an order is placed.
/// Domain events allow the system to react to important domain occurrences
/// without tightly coupling aggregates together.
/// This event might trigger: payment processing, inventory updates, notifications, etc.
/// </summary>
public class OrderPlacedEvent : DomainEvent
{
    /// <summary>
    /// ID of the order that was placed.
    /// </summary>
    public Guid OrderId { get; }

    /// <summary>
    /// ID of the buyer.
    /// </summary>
    public Guid BuyerId { get; }

    /// <summary>
    /// Total amount of the order.
    /// </summary>
    public decimal TotalAmount { get; }

    public OrderPlacedEvent(Guid orderId, Guid buyerId, decimal totalAmount)
    {
        OrderId = orderId;
        BuyerId = buyerId;
        TotalAmount = totalAmount;
    }
}

