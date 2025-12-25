using MediatR;
using TradingCardCommerce.Application.DTOs;

namespace TradingCardCommerce.Application.Commands;

/// <summary>
/// Command to create a new listing.
/// </summary>
public class CreateListingCommand : IRequest<ListingDto>
{
    public Guid SellerId { get; set; }
    public Guid TradingCardId { get; set; }
    public decimal Price { get; set; }
    public string Currency { get; set; } = "USD";
    public string Condition { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public string Description { get; set; } = string.Empty;
}

