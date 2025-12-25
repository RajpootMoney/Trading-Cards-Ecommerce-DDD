using TradingCardCommerce.Domain.Common;
using TradingCardCommerce.Domain.ValueObjects;

namespace TradingCardCommerce.Domain.Entities;

/// <summary>
/// OrderItem Entity - represents a single item in an order.
/// This is a regular entity (not an aggregate root) because it's managed through the Order aggregate.
/// OrderItems cannot exist independently - they're always part of an Order.
/// </summary>
public class OrderItem : BaseEntity
{
    /// <summary>
    /// ID of the listing that was purchased.
    /// </summary>
    public Guid ListingId { get; private set; }

    /// <summary>
    /// Quantity purchased.
    /// </summary>
    public int Quantity { get; private set; }

    /// <summary>
    /// Unit price at the time of purchase.
    /// Stored as a snapshot to preserve historical pricing.
    /// </summary>
    public Money UnitPrice { get; private set; }

    /// <summary>
    /// Subtotal for this item (quantity * unit price).
    /// </summary>
    public Money Subtotal { get; private set; }

    /// <summary>
    /// Parameterless constructor for Entity Framework Core.
    /// EF Core requires a parameterless constructor to materialize entities from the database.
    /// </summary>
    protected OrderItem()
    {
        UnitPrice = Money.Create(0);
        Subtotal = Money.Create(0);
    }

    private OrderItem(Guid listingId, int quantity, Money unitPrice)
    {
        if (listingId == Guid.Empty)
            throw new ArgumentException("Listing ID cannot be empty", nameof(listingId));
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        ListingId = listingId;
        Quantity = quantity;
        UnitPrice = unitPrice ?? throw new ArgumentNullException(nameof(unitPrice));
        Subtotal = unitPrice.Multiply(quantity);
    }

    /// <summary>
    /// Factory method to create an order item.
    /// </summary>
    public static OrderItem Create(Guid listingId, int quantity, Money unitPrice)
    {
        return new OrderItem(listingId, quantity, unitPrice);
    }
}

