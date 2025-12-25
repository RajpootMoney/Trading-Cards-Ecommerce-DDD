using MediatR;
using Microsoft.AspNetCore.Mvc;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Queries;

namespace TradingCardCommerce.Presentation.Controllers;

/// <summary>
/// Trading Cards Controller - handles HTTP requests related to trading cards.
/// This controller uses CQRS pattern via MediatR.
/// </summary>
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")] // API versioning in URL
[ApiVersion("1.0")] // This controller supports v1.0
public class TradingCardsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TradingCardsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Gets all trading cards.
    /// Query operation - read-only.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<TradingCardDto>>> GetAllTradingCards(CancellationToken cancellationToken)
    {
        var query = new GetAllTradingCardsQuery();
        var cards = await _mediator.Send(query, cancellationToken);
        return Ok(cards);
    }
}

