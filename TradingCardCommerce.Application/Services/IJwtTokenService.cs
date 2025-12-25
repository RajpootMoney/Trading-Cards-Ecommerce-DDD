using TradingCardCommerce.Domain.Entities;

namespace TradingCardCommerce.Application.Services;

/// <summary>
/// Service for generating and validating JWT tokens.
/// 
/// AUTHENTICATION: JWT Token Service
/// =================================
/// This service handles JWT (JSON Web Token) creation and validation.
/// 
/// Why Separate Service?
/// - Single Responsibility: Token logic isolated from business logic
/// - Testability: Easy to mock for unit tests
/// - Reusability: Can be used by multiple handlers
/// - Configuration: Centralized token settings
/// </summary>
public interface IJwtTokenService
{
    /// <summary>
    /// Generates a JWT token for a user.
    /// 
    /// JWT Token Generation Process:
    /// 1. Create token claims (user ID, username, role, etc.)
    /// 2. Set expiration time
    /// 3. Sign token with secret key
    /// 4. Return token as string
    /// 
    /// The token will be included in Authorization header: "Bearer {token}"
    /// </summary>
    string GenerateToken(User user);

    /// <summary>
    /// Validates a JWT token and extracts user information.
    /// Returns user ID if token is valid, null otherwise.
    /// </summary>
    Guid? ValidateToken(string token);
}

