using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingCardCommerce.Application.Commands;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Queries;

namespace TradingCardCommerce.Presentation.Controllers;

/// <summary>
/// Listings Controller - handles HTTP requests related to card listings.
/// This controller demonstrates CQRS with both Commands (create) and Queries (read).
/// </summary>
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")] // API versioning in URL
[ApiVersion("1.0")] // This controller supports v1.0
[Authorize] // Global authorization for all endpoints in this controller
public class ListingsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ListingsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Gets all listings.
    /// Query operation - read-only.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<ListingDto>>> GetAllListings(CancellationToken cancellationToken)
    {
        var query = new GetAllListingsQuery();
        var listings = await _mediator.Send(query, cancellationToken);
        return Ok(listings);
    }

    /// <summary>
    /// Creates a new listing.
    /// Command operation - changes state.
    /// 
    /// AUTHORIZATION: Policy-Based Access Control
    /// ==========================================
    /// This endpoint uses the "CanManageListings" policy.
    /// 
    /// Policy Requirements:
    /// - User must be authenticated (have valid JWT token)
    /// - User must have "Seller" or "Admin" role
    /// 
    /// How It Works:
    /// 1. Client sends JWT token in Authorization header
    /// 2. Server validates token and extracts user claims (including role)
    /// 3. Server checks if user's role matches policy requirements
    /// 4. If authorized, request proceeds; otherwise returns 403 Forbidden
    /// 
    /// This demonstrates Policy-Based Authorization - more flexible than simple [Authorize(Roles="Seller")].
    /// </summary>
    [HttpPost]
    [Authorize(Policy = "CanManageListings")] // Requires Seller or Admin role
    public async Task<ActionResult<ListingDto>> CreateListing([FromBody] CreateListingCommand command, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate command is not null
        // ======================================================
        if (command == null)
        {
            return BadRequest("Request body is required");
        }

        try
        {
            var listing = await _mediator.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetAllListings), listing);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}

