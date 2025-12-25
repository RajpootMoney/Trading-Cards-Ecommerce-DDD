using TradingCardCommerce.Domain.Common;
using TradingCardCommerce.Domain.ValueObjects;

namespace TradingCardCommerce.Domain.Entities;

/// <summary>
/// Listing Aggregate Root - represents a card listing for sale.
/// This is an aggregate root because it manages its own lifecycle and business rules.
/// A listing connects a User (seller) with a TradingCard and defines the sale terms.
/// </summary>
public class Listing : BaseEntity
{
    /// <summary>
    /// ID of the user who created this listing (seller).
    /// </summary>
    public Guid SellerId { get; private set; }

    /// <summary>
    /// ID of the trading card being sold.
    /// </summary>
    public Guid TradingCardId { get; private set; }

    /// <summary>
    /// Price of the card (as Money value object).
    /// Using Money ensures currency and amount are always together.
    /// </summary>
    public Money Price { get; private set; }

    /// <summary>
    /// Condition of the card being sold.
    /// </summary>
    public CardCondition Condition { get; private set; }

    /// <summary>
    /// Quantity available for sale.
    /// </summary>
    public int Quantity { get; private set; }

    /// <summary>
    /// Listing status (Active, Sold, Cancelled).
    /// </summary>
    public ListingStatus Status { get; private set; }

    /// <summary>
    /// Description provided by the seller.
    /// </summary>
    public string Description { get; private set; }

    /// <summary>
    /// Date when the listing was created.
    /// </summary>
    public DateTime ListedAt { get; private set; }

    /// <summary>
    /// Parameterless constructor for Entity Framework Core.
    /// EF Core requires a parameterless constructor to materialize entities from the database.
    /// This constructor is protected to prevent direct instantiation while allowing EF Core to use it.
    /// </summary>
    protected Listing()
    {
        // EF Core will set properties via reflection
        Price = Money.Create(0);
        Condition = CardCondition.StandardConditions.Good;
        Description = string.Empty;
    }

    private Listing(
        Guid sellerId,
        Guid tradingCardId,
        Money price,
        CardCondition condition,
        int quantity,
        string description)
    {
        if (sellerId == Guid.Empty)
            throw new ArgumentException("Seller ID cannot be empty", nameof(sellerId));
        if (tradingCardId == Guid.Empty)
            throw new ArgumentException("Trading card ID cannot be empty", nameof(tradingCardId));
        if (quantity <= 0)
            throw new ArgumentException("Quantity must be positive", nameof(quantity));

        SellerId = sellerId;
        TradingCardId = tradingCardId;
        Price = price ?? throw new ArgumentNullException(nameof(price));
        Condition = condition ?? throw new ArgumentNullException(nameof(condition));
        Quantity = quantity;
        Status = ListingStatus.Active;
        Description = description ?? string.Empty;
        ListedAt = DateTime.UtcNow;
    }

    /// <summary>
    /// Factory method to create a new listing.
    /// </summary>
    public static Listing Create(
        Guid sellerId,
        Guid tradingCardId,
        Money price,
        CardCondition condition,
        int quantity,
        string description = "")
    {
        return new Listing(sellerId, tradingCardId, price, condition, quantity, description);
    }

    /// <summary>
    /// Updates the listing price.
    /// </summary>
    public void UpdatePrice(Money newPrice)
    {
        if (Status != ListingStatus.Active)
            throw new InvalidOperationException("Cannot update price of inactive listing");

        Price = newPrice ?? throw new ArgumentNullException(nameof(newPrice));
        SetUpdatedAt();
    }

    /// <summary>
    /// Reduces quantity when a card is sold.
    /// </summary>
    public void ReduceQuantity(int amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive", nameof(amount));
        if (Quantity < amount)
            throw new InvalidOperationException("Insufficient quantity");

        Quantity -= amount;

        // If quantity reaches zero, mark as sold
        if (Quantity == 0)
        {
            Status = ListingStatus.Sold;
        }

        SetUpdatedAt();
    }

    /// <summary>
    /// Cancels the listing.
    /// </summary>
    public void Cancel()
    {
        if (Status == ListingStatus.Sold)
            throw new InvalidOperationException("Cannot cancel a sold listing");

        Status = ListingStatus.Cancelled;
        SetUpdatedAt();
    }

    /// <summary>
    /// Marks the listing as sold.
    /// </summary>
    public void MarkAsSold()
    {
        if (Status != ListingStatus.Active)
            throw new InvalidOperationException("Only active listings can be marked as sold");

        Status = ListingStatus.Sold;
        SetUpdatedAt();
    }
}

/// <summary>
/// Enumeration for listing status.
/// In DDD, enumerations are often used to represent a fixed set of domain values.
/// </summary>
public enum ListingStatus
{
    Active = 1,
    Sold = 2,
    Cancelled = 3
}

