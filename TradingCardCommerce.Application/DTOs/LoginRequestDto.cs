namespace TradingCardCommerce.Application.DTOs;

/// <summary>
/// DTO for login request.
/// Contains credentials needed for authentication.
/// </summary>
public class LoginRequestDto
{
    /// <summary>
    /// Username or email for authentication.
    /// </summary>
    public string UsernameOrEmail { get; set; } = string.Empty;

    /// <summary>
    /// User's password (plain text - will be hashed and compared).
    /// </summary>
    public string Password { get; set; } = string.Empty;
}

