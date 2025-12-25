namespace TradingCardCommerce.Application.DTOs;

/// <summary>
/// DTO for user registration request.
/// </summary>
public class RegisterRequestDto
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string Role { get; set; } = "Buyer"; // Default role
}

