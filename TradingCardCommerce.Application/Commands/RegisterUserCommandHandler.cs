using MediatR;
using Microsoft.Extensions.Logging;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Exceptions;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;

namespace TradingCardCommerce.Application.Commands;

/// <summary>
/// Command handler for user registration.
/// 
/// AUTHENTICATION: User Registration
/// =================================
/// This handler creates a new user with a hashed password.
/// 
/// Security Best Practices:
/// 1. Password Hashing: Never store passwords in plain text
/// 2. Password Validation: Enforce strong password requirements
/// 3. Unique Username/Email: Prevent duplicate accounts
/// 4. Default Role: Assign appropriate default role (Buyer)
/// </summary>
public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, UserDto>
{
    private readonly IUserRepository _userRepository;
    private readonly ILogger<RegisterUserCommandHandler> _logger;

    public RegisterUserCommandHandler(
        IUserRepository userRepository,
        ILogger<RegisterUserCommandHandler> logger)
    {
        _userRepository = userRepository;
        _logger = logger;
    }

    public async Task<UserDto> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate request is not null
        // ======================================================
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request), "Registration request cannot be null");
        }

        // RUNTIME ERROR PREVENTION: Validate required fields
        // ===================================================
        if (string.IsNullOrWhiteSpace(request.Username))
        {
            throw new ArgumentException("Username is required", nameof(request));
        }
        if (string.IsNullOrWhiteSpace(request.Email))
        {
            throw new ArgumentException("Email is required", nameof(request));
        }

        _logger.LogInformation("Registering new user: {Username}", request.Username);

        try
        {
            // Validate password strength
            if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 6)
            {
                throw new BusinessRuleViolationException("Password must be at least 6 characters long");
            }

            // Check if username already exists
            var existingUser = await _userRepository.GetByUsernameAsync(request.Username, cancellationToken);
            if (existingUser != null)
            {
                _logger.LogWarning("Registration failed: Username already exists: {Username}", request.Username);
                throw new BusinessRuleViolationException($"Username '{request.Username}' already exists");
            }

            // Check if email already exists
            existingUser = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
            if (existingUser != null)
            {
                _logger.LogWarning("Registration failed: Email already exists: {Email}", request.Email);
                throw new BusinessRuleViolationException($"Email '{request.Email}' already exists");
            }

            // Hash password
            // IMPORTANT: Never store passwords in plain text!
            // BCrypt is a strong hashing algorithm that includes salt automatically
            var passwordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);

            // Create user with hashed password
            var user = User.Create(
                request.Username,
                request.Email,
                request.FullName,
                passwordHash,
                request.Role);

            // Persist user
            await _userRepository.AddAsync(user, cancellationToken);

            _logger.LogInformation("User registered successfully: {UserId}, {Username}", user.Id, user.Username);

            // Return user DTO (without password hash)
            return new UserDto
            {
                Id = user.Id,
                Username = user.Username,
                Email = user.Email,
                FullName = user.FullName,
                Balance = user.Balance,
                SellerRating = user.SellerRating,
                RatingCount = user.RatingCount,
                CreatedAt = user.CreatedAt
            };
        }
        catch (BusinessRuleViolationException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error registering user: {Username}", request.Username);
            throw;
        }
    }
}

