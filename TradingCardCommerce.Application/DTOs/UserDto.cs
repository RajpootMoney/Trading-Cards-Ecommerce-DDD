namespace TradingCardCommerce.Application.DTOs;

/// <summary>
/// Data Transfer Object (DTO) for User.
/// DTOs are used to transfer data between layers without exposing domain entities.
/// This follows the principle of separation of concerns - the presentation layer
/// doesn't need to know about domain entities.
/// </summary>
public class UserDto
{
    public Guid Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public decimal Balance { get; set; }
    public decimal SellerRating { get; set; }
    public int RatingCount { get; set; }
    public DateTime CreatedAt { get; set; }
}

