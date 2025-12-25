using MediatR;
using Microsoft.Extensions.Logging;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Exceptions;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;

namespace TradingCardCommerce.Application.Commands;

/// <summary>
/// Command handler for CreateUserCommand.
/// Command handlers contain the application logic for processing commands.
/// They orchestrate domain entities and repositories to fulfill the use case.
/// Enterprise best practices: Logging, proper exception handling, and error tracking.
/// 
/// CACHING BEST PRACTICE: Cache Invalidation on Write Operations
/// ==============================================================
/// When data is created, updated, or deleted, we must invalidate related caches
/// to prevent serving stale data. This handler invalidates the "users:all" cache
/// when a new user is created.
/// </summary>
public class CreateUserCommandHandler : IRequestHandler<CreateUserCommand, UserDto>
{
    private readonly IUserRepository _userRepository;
    private readonly ICacheService _cacheService;
    private readonly ILogger<CreateUserCommandHandler> _logger;

    public CreateUserCommandHandler(
        IUserRepository userRepository,
        ICacheService cacheService,
        ILogger<CreateUserCommandHandler> logger)
    {
        _userRepository = userRepository;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<UserDto> Handle(CreateUserCommand request, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate request is not null
        // ======================================================
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request), "Create user request cannot be null");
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

        _logger.LogInformation(
            "Creating new user with username: {Username}, email: {Email}",
            request.Username,
            request.Email);

        try
        {
            // Check if username already exists
            var existingUser = await _userRepository.GetByUsernameAsync(request.Username, cancellationToken);
            if (existingUser != null)
            {
                _logger.LogWarning(
                    "Attempt to create user with existing username: {Username}",
                    request.Username);
                throw new BusinessRuleViolationException($"Username '{request.Username}' already exists");
            }

            // Check if email already exists
            existingUser = await _userRepository.GetByEmailAsync(request.Email, cancellationToken);
            if (existingUser != null)
            {
                _logger.LogWarning(
                    "Attempt to create user with existing email: {Email}",
                    request.Email);
                throw new BusinessRuleViolationException($"Email '{request.Email}' already exists");
            }

        // Create domain entity using factory method
        // Note: This handler is for backward compatibility
        // New users should use RegisterUserCommand which includes password hashing
        var passwordHash = BCrypt.Net.BCrypt.HashPassword("TempPassword123!"); // Temporary password
        var user = User.Create(request.Username, request.Email, request.FullName, passwordHash, "Buyer");

            // Persist the entity
            await _userRepository.AddAsync(user, cancellationToken);

            // CACHING BEST PRACTICE: Invalidate Cache After Write Operation
            // ==============================================================
            // When a new user is created, the "users:all" cache becomes stale.
            // Invalidate it so the next query will fetch fresh data from the database.
            await _cacheService.RemoveByPatternAsync("users:*", cancellationToken);
            _logger.LogDebug("Invalidated cache pattern: users:*");

            _logger.LogInformation(
                "User created successfully. UserId: {UserId}, Username: {Username}",
                user.Id,
                user.Username);

            // Map domain entity to DTO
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
            // Re-throw business rule violations as-is
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error creating user. Username: {Username}, Email: {Email}",
                request.Username,
                request.Email);
            throw;
        }
    }
}

