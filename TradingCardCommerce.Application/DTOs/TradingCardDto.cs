namespace TradingCardCommerce.Application.DTOs;

/// <summary>
/// DTO for TradingCard entity.
/// </summary>
public class TradingCardDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string SetName { get; set; } = string.Empty;
    public string CardNumber { get; set; } = string.Empty;
    public string Rarity { get; set; } = string.Empty;
    public string CardType { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? ImageUrl { get; set; }
}

