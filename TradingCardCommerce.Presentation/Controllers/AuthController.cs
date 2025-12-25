using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TradingCardCommerce.Application.Commands;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Exceptions;

namespace TradingCardCommerce.Presentation.Controllers;

/// <summary>
/// Authentication Controller - handles user authentication and registration.
/// 
/// AUTHENTICATION ENDPOINTS:
/// ========================
/// This controller provides endpoints for:
/// - User registration (public)
/// - User login (public) - returns JWT token
/// - Token validation (protected)
/// 
/// Security Notes:
/// - Registration and login are public (no authentication required)
/// - Other endpoints require valid JWT token
/// - Passwords are hashed using BCrypt before storage
/// - JWT tokens expire after 1 hour
/// </summary>
[ApiController]
[Route("api/v{version:apiVersion}/[controller]")] // API versioning in URL
[ApiVersion("1.0")] // This controller supports v1.0
public class AuthController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ILogger<AuthController> _logger;

    public AuthController(IMediator mediator, ILogger<AuthController> logger)
    {
        _mediator = mediator;
        _logger = logger;
    }

    /// <summary>
    /// Registers a new user.
    /// 
    /// AUTHENTICATION: User Registration
    /// =================================
    /// This endpoint allows new users to create an account.
    /// 
    /// Process:
    /// 1. Validates input (username, email, password)
    /// 2. Checks if username/email already exists
    /// 3. Hashes password (BCrypt)
    /// 4. Creates user with default role "Buyer"
    /// 5. Returns user information (without password)
    /// 
    /// Security:
    /// - Password is hashed before storage (never stored in plain text)
    /// - Username and email must be unique
    /// - Password must be at least 6 characters
    /// </summary>
    [HttpPost("register")]
    [AllowAnonymous] // Public endpoint - no authentication required
    public async Task<ActionResult<UserDto>> Register([FromBody] RegisterRequestDto request, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate request is not null
        // ======================================================
        // If request body is null or malformed, accessing properties will throw NullReferenceException.
        // Model validation should catch this, but we add explicit check for safety.
        if (request == null)
        {
            _logger.LogWarning("Registration attempt with null request body");
            return BadRequest("Request body is required");
        }

        try
        {
            var command = new RegisterUserCommand
            {
                Username = request.Username,
                Email = request.Email,
                FullName = request.FullName,
                Password = request.Password,
                Role = request.Role
            };

            var user = await _mediator.Send(command, cancellationToken);
            return CreatedAtAction(nameof(Register), user);
        }
        catch (Exception ex) when (ex is BusinessRuleViolationException || ex is ArgumentException)
        {
            return BadRequest(ex.Message);
        }
    }

    /// <summary>
    /// Authenticates a user and returns JWT token.
    /// 
    /// AUTHENTICATION: Login with JWT
    /// ==============================
    /// This endpoint authenticates users and generates JWT tokens.
    /// 
    /// Process:
    /// 1. Finds user by username or email
    /// 2. Verifies password (compares with stored hash)
    /// 3. Generates JWT token with user claims (ID, role, etc.)
    /// 4. Returns token and user information
    /// 
    /// JWT Token Usage:
    /// - Client stores token (localStorage or cookie)
    /// - Client sends token in Authorization header: "Bearer {token}"
    /// - Server validates token on each protected request
    /// 
    /// Security:
    /// - Password verification is timing-attack resistant (BCrypt)
    /// - Token expires after 1 hour
    /// - Invalid credentials return generic error (don't reveal if user exists)
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous] // Public endpoint - no authentication required
    public async Task<ActionResult<LoginResponseDto>> Login([FromBody] LoginRequestDto request, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate request is not null
        // ======================================================
        // If request body is null or malformed, accessing properties will throw NullReferenceException.
        if (request == null)
        {
            _logger.LogWarning("Login attempt with null request body");
            return BadRequest("Request body is required");
        }

        try
        {
            var command = new LoginCommand
            {
                UsernameOrEmail = request.UsernameOrEmail,
                Password = request.Password
            };

            var response = await _mediator.Send(command, cancellationToken);
            return Ok(response);
        }
        catch (EntityNotFoundException)
        {
            // Don't reveal if user exists - security best practice
            return Unauthorized("Invalid username or password");
        }
        catch (BusinessRuleViolationException ex)
        {
            return Unauthorized(ex.Message);
        }
    }

    /// <summary>
    /// Validates the current user's token and returns user information.
    /// 
    /// AUTHORIZATION: Token Validation
    /// ===============================
    /// This endpoint demonstrates how to access authenticated user information.
    /// 
    /// Usage:
    /// - Client sends JWT token in Authorization header
    /// - Server validates token and extracts user claims
    /// - Returns current user information
    /// 
    /// This endpoint requires authentication (marked with [Authorize]).
    /// </summary>
    [HttpGet("me")]
    [Authorize] // Requires valid JWT token
    public IActionResult GetCurrentUser()
    {
        // User information is available from JWT claims
        var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        var username = User.FindFirst(System.Security.Claims.ClaimTypes.Name)?.Value;
        var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
        var role = User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value;

        return Ok(new
        {
            UserId = userId,
            Username = username,
            Email = email,
            Role = role
        });
    }
}

