using MediatR;
using Microsoft.Extensions.Logging;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Exceptions;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Repositories;

namespace TradingCardCommerce.Application.Commands;

/// <summary>
/// Command handler for user login.
/// 
/// AUTHENTICATION: Login Process
/// ==============================
/// This handler authenticates users and generates JWT tokens.
/// 
/// Authentication Flow:
/// 1. User provides username/email and password
/// 2. System finds user by username or email
/// 3. System verifies password (compare hash)
/// 4. If valid, generate JWT token
/// 5. Return token to client
/// 
/// Security Features:
/// - Password verification using BCrypt (timing attack resistant)
/// - JWT token with expiration
/// - No password in response
/// </summary>
public class LoginCommandHandler : IRequestHandler<LoginCommand, LoginResponseDto>
{
    private readonly IUserRepository _userRepository;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ILogger<LoginCommandHandler> _logger;

    public LoginCommandHandler(
        IUserRepository userRepository,
        IJwtTokenService jwtTokenService,
        ILogger<LoginCommandHandler> logger)
    {
        _userRepository = userRepository;
        _jwtTokenService = jwtTokenService;
        _logger = logger;
    }

    public async Task<LoginResponseDto> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate request is not null
        // ======================================================
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request), "Login request cannot be null");
        }

        // RUNTIME ERROR PREVENTION: Validate required fields
        // ===================================================
        if (string.IsNullOrWhiteSpace(request.UsernameOrEmail))
        {
            throw new ArgumentException("Username or email is required", nameof(request));
        }
        if (string.IsNullOrWhiteSpace(request.Password))
        {
            throw new ArgumentException("Password is required", nameof(request));
        }

        _logger.LogInformation("Login attempt for: {UsernameOrEmail}", request.UsernameOrEmail);

        try
        {
            // Find user by username or email
            var user = await _userRepository.GetByUsernameAsync(request.UsernameOrEmail, cancellationToken)
                ?? await _userRepository.GetByEmailAsync(request.UsernameOrEmail, cancellationToken);

            if (user == null)
            {
                _logger.LogWarning("Login failed: User not found: {UsernameOrEmail}", request.UsernameOrEmail);
                throw new EntityNotFoundException("User", request.UsernameOrEmail);
            }

            // Verify password
            // BCrypt.Verify automatically handles salt and timing attack prevention
            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                _logger.LogWarning("Login failed: Invalid password for user: {UserId}", user.Id);
                throw new BusinessRuleViolationException("Invalid username or password");
            }

            // Generate JWT token
            var token = _jwtTokenService.GenerateToken(user);

            _logger.LogInformation("Login successful: {UserId}, {Username}", user.Id, user.Username);

            // Return token and user info
            return new LoginResponseDto
            {
                Token = token,
                ExpiresAt = DateTime.UtcNow.AddHours(1), // Token expires in 1 hour
                User = new UserDto
                {
                    Id = user.Id,
                    Username = user.Username,
                    Email = user.Email,
                    FullName = user.FullName,
                    Balance = user.Balance,
                    SellerRating = user.SellerRating,
                    RatingCount = user.RatingCount,
                    CreatedAt = user.CreatedAt
                }
            };
        }
        catch (EntityNotFoundException)
        {
            throw;
        }
        catch (BusinessRuleViolationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during login: {UsernameOrEmail}", request.UsernameOrEmail);
            throw;
        }
    }
}

