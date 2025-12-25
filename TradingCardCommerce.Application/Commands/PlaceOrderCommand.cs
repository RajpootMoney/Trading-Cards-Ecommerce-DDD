using MediatR;
using TradingCardCommerce.Application.DTOs;

namespace TradingCardCommerce.Application.Commands;

/// <summary>
/// Command to place an order.
/// </summary>
public class PlaceOrderCommand : IRequest<OrderDto>
{
    public Guid BuyerId { get; set; }
    public string ShippingAddress { get; set; } = string.Empty;
    public List<OrderItemRequest> Items { get; set; } = new();
}

/// <summary>
/// Request item for order placement.
/// </summary>
public class OrderItemRequest
{
    public Guid ListingId { get; set; }
    public int Quantity { get; set; }
}

