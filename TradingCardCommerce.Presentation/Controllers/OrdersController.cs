using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingCardCommerce.Application.Commands;
using TradingCardCommerce.Application.DTOs;

namespace TradingCardCommerce.Presentation.Controllers;

/// <summary>
/// Orders Controller - handles HTTP requests related to orders.
/// This controller demonstrates Command operations for order management.
/// </summary>
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")] // API versioning in URL
[ApiVersion("1.0")] // This controller supports v1.0
[Authorize] // Global authorization for all endpoints in this controller
public class OrdersController : ControllerBase
{
    private readonly IMediator _mediator;

    public OrdersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Places a new order.
    /// Command operation - changes state (creates order, deducts funds, updates inventory).
    /// This is a complex command that orchestrates multiple domain operations.
    /// 
    /// AUTHORIZATION: Role-Based Access Control (RBAC)
    /// ================================================
    /// This endpoint requires authentication and uses role-based authorization.
    /// 
    /// Authorization Requirements:
    /// - User must be authenticated (valid JWT token)
    /// - User must have "Buyer", "Seller", or "Admin" role
    /// 
    /// Why Multiple Roles?
    /// - Buyers: Can place orders to purchase cards
    /// - Sellers: Can place orders (e.g., to buy cards for inventory)
    /// - Admins: Full access for management purposes
    /// 
    /// This demonstrates RBAC - users are granted access based on their role.
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "CanManageOrders")] // Requires Buyer, Seller, or Admin role
    public async Task<ActionResult<OrderDto>> PlaceOrder([FromBody] PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate command is not null
        // ======================================================
        if (command == null)
        {
            return BadRequest("Request body is required");
        }

        // RUNTIME ERROR PREVENTION: Validate Items collection is not null
        // ===============================================================
        if (command.Items == null || command.Items.Count == 0)
        {
            return BadRequest("Order must contain at least one item");
        }

        try
        {
            var order = await _mediator.Send(command, cancellationToken);
            return CreatedAtAction(nameof(PlaceOrder), new { id = order.Id }, order);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}

