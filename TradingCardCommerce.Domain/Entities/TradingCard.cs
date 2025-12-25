using TradingCardCommerce.Domain.Common;
using TradingCardCommerce.Domain.ValueObjects;

namespace TradingCardCommerce.Domain.Entities;

/// <summary>
/// TradingCard Entity - represents a trading card in the system.
/// This is a regular entity (not an aggregate root) because it's managed through other aggregates.
/// </summary>
public class TradingCard : BaseEntity
{
    /// <summary>
    /// Name of the card (e.g., "Charizard Base Set").
    /// </summary>
    public string Name { get; private set; }

    /// <summary>
    /// Card set name (e.g., "Base Set", "Jungle", "Fossil").
    /// </summary>
    public string SetName { get; private set; }

    /// <summary>
    /// Card number in the set.
    /// </summary>
    public string CardNumber { get; private set; }

    /// <summary>
    /// Card rarity (e.g., "Common", "Uncommon", "Rare", "Ultra Rare").
    /// </summary>
    public string Rarity { get; private set; }

    /// <summary>
    /// Card type (e.g., "Pokemon", "Magic: The Gathering", "Yu-Gi-Oh!").
    /// </summary>
    public string CardType { get; private set; }

    /// <summary>
    /// Description of the card.
    /// </summary>
    public string Description { get; private set; }

    /// <summary>
    /// Image URL for the card.
    /// </summary>
    public string? ImageUrl { get; private set; }

    private TradingCard(
        string name,
        string setName,
        string cardNumber,
        string rarity,
        string cardType,
        string description,
        string? imageUrl = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty", nameof(name));
        if (string.IsNullOrWhiteSpace(setName))
            throw new ArgumentException("Set name cannot be empty", nameof(setName));
        if (string.IsNullOrWhiteSpace(cardType))
            throw new ArgumentException("Card type cannot be empty", nameof(cardType));

        Name = name;
        SetName = setName;
        CardNumber = cardNumber ?? string.Empty;
        Rarity = rarity ?? "Common";
        CardType = cardType;
        Description = description ?? string.Empty;
        ImageUrl = imageUrl;
    }

    /// <summary>
    /// Factory method to create a new TradingCard.
    /// </summary>
    public static TradingCard Create(
        string name,
        string setName,
        string cardNumber,
        string rarity,
        string cardType,
        string description,
        string? imageUrl = null)
    {
        return new TradingCard(name, setName, cardNumber, rarity, cardType, description, imageUrl);
    }

    /// <summary>
    /// Updates card information.
    /// </summary>
    public void UpdateDetails(string name, string description, string? imageUrl = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Name cannot be empty", nameof(name));

        Name = name;
        Description = description ?? string.Empty;
        ImageUrl = imageUrl;
        SetUpdatedAt();
    }
}

