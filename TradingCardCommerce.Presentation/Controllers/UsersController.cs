using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingCardCommerce.Application.Commands;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Queries;

namespace TradingCardCommerce.Presentation.Controllers;

/// <summary>
/// Users Controller - handles HTTP requests related to users.
/// This controller follows CQRS pattern by using MediatR to send commands and queries.
/// Controllers are thin - they only handle HTTP concerns and delegate to application layer.
/// </summary>
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")] // API versioning in URL
[ApiVersion("1.0")] // This controller supports v1.0
[Authorize]
public class UsersController : ControllerBase
{
    private readonly IMediator _mediator;

    public UsersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    /// <summary>
    /// Gets all users.
    /// This is a Query operation - it doesn't change state.
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserDto>>> GetAllUsers(CancellationToken cancellationToken)
    {
        var query = new GetAllUsersQuery();
        var users = await _mediator.Send(query, cancellationToken);
        return Ok(users);
    }

    /// <summary>
    /// Gets a user by ID.
    /// This is a Query operation.
    /// </summary>
    [HttpGet("{id}")]
    public async Task<ActionResult<UserDto>> GetUserById(Guid id, CancellationToken cancellationToken)
    {
        var query = new GetUserByIdQuery { UserId = id };
        var user = await _mediator.Send(query, cancellationToken);

        if (user == null)
            return NotFound();

        return Ok(user);
    }

    /// <summary>
    /// Creates a new user.
    /// This is a Command operation - it changes state.
    /// </summary>
    [HttpPost]
    public async Task<ActionResult<UserDto>> CreateUser([FromBody] CreateUserCommand command, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate command is not null
        // ======================================================
        if (command == null)
        {
            return BadRequest("Request body is required");
        }

        try
        {
            var user = await _mediator.Send(command, cancellationToken);
            return CreatedAtAction(nameof(GetUserById), new { id = user.Id }, user);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(ex.Message);
        }
    }
}

