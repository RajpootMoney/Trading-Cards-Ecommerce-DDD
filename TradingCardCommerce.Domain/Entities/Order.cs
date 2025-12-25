using TradingCardCommerce.Domain.Common;
using TradingCardCommerce.Domain.ValueObjects;

namespace TradingCardCommerce.Domain.Entities;

/// <summary>
/// Order Aggregate Root - represents a purchase order in the system.
/// Orders are aggregate roots because they manage their own lifecycle and business rules.
/// An order contains order items and manages the overall order state.
/// </summary>
public class Order : BaseEntity
{
    /// <summary>
    /// ID of the user who placed the order (buyer).
    /// </summary>
    public Guid BuyerId { get; private set; }

    /// <summary>
    /// Order status (Pending, Confirmed, Shipped, Delivered, Cancelled).
    /// </summary>
    public OrderStatus Status { get; private set; }

    /// <summary>
    /// Total amount of the order.
    /// </summary>
    public Money TotalAmount { get; private set; }

    /// <summary>
    /// Collection of order items.
    /// This is a navigation property - in EF Core, this would be configured as a collection.
    /// </summary>
    private readonly List<OrderItem> _items = new();
    public IReadOnlyCollection<OrderItem> Items => _items.AsReadOnly();

    /// <summary>
    /// Shipping address for the order.
    /// </summary>
    public string ShippingAddress { get; private set; }

    /// <summary>
    /// Date when the order was placed.
    /// </summary>
    public DateTime OrderDate { get; private set; }

    /// <summary>
    /// Parameterless constructor for Entity Framework Core.
    /// EF Core requires a parameterless constructor to materialize entities from the database.
    /// </summary>
    protected Order()
    {
        TotalAmount = Money.Create(0);
        ShippingAddress = string.Empty;
        _items = new List<OrderItem>();
    }

    private Order(Guid buyerId, string shippingAddress)
    {
        if (buyerId == Guid.Empty)
            throw new ArgumentException("Buyer ID cannot be empty", nameof(buyerId));
        if (string.IsNullOrWhiteSpace(shippingAddress))
            throw new ArgumentException("Shipping address cannot be empty", nameof(shippingAddress));

        BuyerId = buyerId;
        Status = OrderStatus.Pending;
        TotalAmount = Money.Create(0);
        ShippingAddress = shippingAddress;
        OrderDate = DateTime.UtcNow;
    }

    /// <summary>
    /// Factory method to create a new order.
    /// </summary>
    public static Order Create(Guid buyerId, string shippingAddress)
    {
        return new Order(buyerId, shippingAddress);
    }

    /// <summary>
    /// Adds an item to the order.
    /// This method enforces business rules (e.g., cannot add items to a completed order).
    /// </summary>
    public void AddItem(Guid listingId, int quantity, Money unitPrice)
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException("Cannot add items to a non-pending order");
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        var item = OrderItem.Create(listingId, quantity, unitPrice);
        _items.Add(item);

        // Recalculate total
        RecalculateTotal();
        SetUpdatedAt();
    }

    /// <summary>
    /// Confirms the order.
    /// </summary>
    public void Confirm()
    {
        if (Status != OrderStatus.Pending)
            throw new InvalidOperationException("Only pending orders can be confirmed");
        if (_items.Count == 0)
            throw new InvalidOperationException("Cannot confirm an order with no items");

        Status = OrderStatus.Confirmed;
        SetUpdatedAt();
    }

    /// <summary>
    /// Marks the order as shipped.
    /// </summary>
    public void MarkAsShipped()
    {
        if (Status != OrderStatus.Confirmed)
            throw new InvalidOperationException("Only confirmed orders can be shipped");

        Status = OrderStatus.Shipped;
        SetUpdatedAt();
    }

    /// <summary>
    /// Marks the order as delivered.
    /// </summary>
    public void MarkAsDelivered()
    {
        if (Status != OrderStatus.Shipped)
            throw new InvalidOperationException("Only shipped orders can be delivered");

        Status = OrderStatus.Delivered;
        SetUpdatedAt();
    }

    /// <summary>
    /// Cancels the order.
    /// </summary>
    public void Cancel()
    {
        if (Status == OrderStatus.Delivered || Status == OrderStatus.Shipped)
            throw new InvalidOperationException("Cannot cancel a shipped or delivered order");

        Status = OrderStatus.Cancelled;
        SetUpdatedAt();
    }

    /// <summary>
    /// Recalculates the total amount based on order items.
    /// This is a private method that maintains consistency within the aggregate.
    /// </summary>
    private void RecalculateTotal()
    {
        var total = _items.Aggregate(
            Money.Create(0),
            (sum, item) => sum.Add(item.Subtotal));

        TotalAmount = total;
    }
}

/// <summary>
/// Order status enumeration.
/// </summary>
public enum OrderStatus
{
    Pending = 1,
    Confirmed = 2,
    Shipped = 3,
    Delivered = 4,
    Cancelled = 5
}

