using Microsoft.EntityFrameworkCore;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.ValueObjects;

namespace TradingCardCommerce.Infrastructure.Data;

/// <summary>
/// Database initializer for
/// ing sample data.
/// This class is responsible for populating the database with initial data
/// when the application starts (in development) or when explicitly called.
/// </summary>
public static class DbInitializer
{
    /// <summary>
    /// Initializes the database with seed data.
    /// </summary>
    public static async Task InitializeAsync(ApplicationDbContext context)
    {
        // Ensure database is created
        await context.Database.EnsureCreatedAsync();

        // Check if data already exists
        if (await context.Users.AnyAsync())
        {
            return; // Database already seeded
        }

        // Seed Users
        // IMPORTANT: In production, use strong, unique passwords!
        // For demo purposes, all users have password "Password123!"
        var defaultPassword = "Password123!";
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(defaultPassword);

        var users = new List<User>
        {
            User.Create("john_doe", "john.doe@example.com", "John Doe", passwordHash, "Buyer"),
            User.Create(
                "jane_smith",
                "jane.smith@example.com",
                "Jane Smith",
                passwordHash,
                "Seller"
            ),
            User.Create(
                "bob_wilson",
                "bob.wilson@example.com",
                "Bob Wilson",
                passwordHash,
                "Buyer"
            ),
            User.Create(
                "alice_brown",
                "alice.brown@example.com",
                "Alice Brown",
                passwordHash,
                "Admin"
            ),
            User.Create(
                "charlie_davis",
                "charlie.davis@example.com",
                "Charlie Davis",
                passwordHash,
                "Seller"
            )
        };

        // Add initial balances
        // RUNTIME ERROR PREVENTION: Validate users list has expected count
        // ==================================================================
        // Index access can throw IndexOutOfRangeException if list is shorter than expected
        if (users.Count >= 5)
        {
            users[0].AddFunds(1000.00m);
            users[1].AddFunds(500.00m);
            users[2].AddFunds(750.00m);
            users[3].AddFunds(1200.00m);
            users[4].AddFunds(300.00m);
        }

        await context.Users.AddRangeAsync(users);
        await context.SaveChangesAsync();

        // Seed Trading Cards
        var tradingCards = new List<TradingCard>
        {
            TradingCard.Create(
                "Charizard",
                "Base Set",
                "4",
                "Rare Holo",
                "Pokemon",
                "The legendary fire-breathing Pokemon. One of the most sought-after cards.",
                "https://example.com/images/charizard.jpg"
            ),
            TradingCard.Create(
                "Pikachu",
                "Base Set",
                "58",
                "Common",
                "Pokemon",
                "The iconic electric mouse Pokemon.",
                "https://example.com/images/pikachu.jpg"
            ),
            TradingCard.Create(
                "Blastoise",
                "Base Set",
                "2",
                "Rare Holo",
                "Pokemon",
                "The final evolution of Squirtle. A powerful water-type Pokemon.",
                "https://example.com/images/blastoise.jpg"
            ),
            TradingCard.Create(
                "Black Lotus",
                "Alpha",
                "1",
                "Rare",
                "Magic: The Gathering",
                "One of the most powerful and valuable cards in Magic: The Gathering.",
                "https://example.com/images/black_lotus.jpg"
            ),
            TradingCard.Create(
                "Blue-Eyes White Dragon",
                "Legend of Blue Eyes White Dragon",
                "001",
                "Ultra Rare",
                "Yu-Gi-Oh!",
                "The legendary dragon card. Extremely powerful and rare.",
                "https://example.com/images/blue_eyes.jpg"
            ),
            TradingCard.Create(
                "Venusaur",
                "Base Set",
                "15",
                "Rare Holo",
                "Pokemon",
                "The final evolution of Bulbasaur. A powerful grass-type Pokemon.",
                "https://example.com/images/venusaur.jpg"
            ),
            TradingCard.Create(
                "Mewtwo",
                "Base Set",
                "10",
                "Rare Holo",
                "Pokemon",
                "The genetically engineered psychic Pokemon. Extremely powerful.",
                "https://example.com/images/mewtwo.jpg"
            ),
            TradingCard.Create(
                "Lightning Bolt",
                "Alpha",
                "161",
                "Common",
                "Magic: The Gathering",
                "A classic instant spell that deals 3 damage.",
                "https://example.com/images/lightning_bolt.jpg"
            ),
            TradingCard.Create(
                "Dark Magician",
                "Legend of Blue Eyes White Dragon",
                "006",
                "Ultra Rare",
                "Yu-Gi-Oh!",
                "The ultimate wizard in terms of attack and defense.",
                "https://example.com/images/dark_magician.jpg"
            ),
            TradingCard.Create(
                "Alakazam",
                "Base Set",
                "1",
                "Rare Holo",
                "Pokemon",
                "A powerful psychic-type Pokemon with incredible mental abilities.",
                "https://example.com/images/alakazam.jpg"
            )
        };

        await context.TradingCards.AddRangeAsync(tradingCards);
        await context.SaveChangesAsync();

        // Seed Listings
        var listings = new List<Listing>
        {
            Listing.Create(
                users[0].Id,
                tradingCards[0].Id, // Charizard
                Money.Create(500.00m, "USD"),
                CardCondition.StandardConditions.NearMint,
                1,
                "Near mint condition Charizard from Base Set. Minor edge wear."
            ),
            Listing.Create(
                users[1].Id,
                tradingCards[0].Id, // Charizard
                Money.Create(450.00m, "USD"),
                CardCondition.StandardConditions.Good,
                1,
                "Good condition Charizard. Some wear but still a great card."
            ),
            Listing.Create(
                users[2].Id,
                tradingCards[3].Id, // Black Lotus
                Money.Create(15000.00m, "USD"),
                CardCondition.StandardConditions.Mint,
                1,
                "Mint condition Black Lotus. Extremely rare and valuable."
            ),
            Listing.Create(
                users[0].Id,
                tradingCards[1].Id, // Pikachu
                Money.Create(5.00m, "USD"),
                CardCondition.StandardConditions.Excellent,
                3,
                "Excellent condition Pikachu cards. Great for collectors."
            ),
            Listing.Create(
                users[3].Id,
                tradingCards[4].Id, // Blue-Eyes White Dragon
                Money.Create(200.00m, "USD"),
                CardCondition.StandardConditions.NearMint,
                1,
                "Near mint Blue-Eyes White Dragon. First edition."
            ),
            Listing.Create(
                users[1].Id,
                tradingCards[2].Id, // Blastoise
                Money.Create(300.00m, "USD"),
                CardCondition.StandardConditions.NearMint,
                1,
                "Near mint Blastoise. Great condition."
            ),
            Listing.Create(
                users[4].Id,
                tradingCards[5].Id, // Venusaur
                Money.Create(250.00m, "USD"),
                CardCondition.StandardConditions.Excellent,
                1,
                "Excellent condition Venusaur. Minor wear on edges."
            ),
            Listing.Create(
                users[2].Id,
                tradingCards[6].Id, // Mewtwo
                Money.Create(400.00m, "USD"),
                CardCondition.StandardConditions.NearMint,
                1,
                "Near mint Mewtwo. One of the most powerful Pokemon cards."
            ),
            Listing.Create(
                users[3].Id,
                tradingCards[7].Id, // Lightning Bolt
                Money.Create(10.00m, "USD"),
                CardCondition.StandardConditions.Good,
                5,
                "Good condition Lightning Bolt cards. Classic Magic card."
            ),
            Listing.Create(
                users[0].Id,
                tradingCards[8].Id, // Dark Magician
                Money.Create(150.00m, "USD"),
                CardCondition.StandardConditions.NearMint,
                1,
                "Near mint Dark Magician. Iconic Yu-Gi-Oh! card."
            )
        };

        await context.Listings.AddRangeAsync(listings);
        await context.SaveChangesAsync();
    }
}
