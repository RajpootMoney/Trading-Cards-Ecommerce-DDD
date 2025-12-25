namespace TradingCardCommerce.Application.DTOs;

/// <summary>
/// DTO for Listing entity.
/// </summary>
public class ListingDto
{
    public Guid Id { get; set; }
    public Guid SellerId { get; set; }
    public string SellerName { get; set; } = string.Empty;
    public Guid TradingCardId { get; set; }
    public string TradingCardName { get; set; } = string.Empty;
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";
    public string Condition { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public DateTime ListedAt { get; set; }
}

