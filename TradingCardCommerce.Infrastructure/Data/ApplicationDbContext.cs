using Microsoft.EntityFrameworkCore;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.ValueObjects;

namespace TradingCardCommerce.Infrastructure.Data;

/// <summary>
/// Entity Framework Core DbContext for the application.
/// This is part of the Infrastructure layer and handles data persistence.
/// The DbContext is configured to work with SQLite database.
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // DbSets represent tables in the database
    public DbSet<User> Users { get; set; }
    public DbSet<TradingCard> TradingCards { get; set; }
    public DbSet<Listing> Listings { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure User entity
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Username).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
            entity.Property(e => e.FullName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.PasswordHash).IsRequired().HasMaxLength(500); // BCrypt hashes are long
            entity.Property(e => e.Role).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Balance).HasColumnType("decimal(18,2)");
            entity.Property(e => e.SellerRating).HasColumnType("decimal(3,2)");
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
        });

        // Configure TradingCard entity
        modelBuilder.Entity<TradingCard>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.SetName).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CardNumber).HasMaxLength(50);
            entity.Property(e => e.Rarity).HasMaxLength(50);
            entity.Property(e => e.CardType).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.ImageUrl).HasMaxLength(500);
        });

        // Configure Listing entity
        // Value Objects (Money, CardCondition) are stored as owned entities
        modelBuilder.Entity<Listing>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SellerId).IsRequired();
            entity.Property(e => e.TradingCardId).IsRequired();
            entity.Property(e => e.Quantity).IsRequired();
            entity.Property(e => e.Status).IsRequired().HasConversion<int>();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.ListedAt).IsRequired();

            // Configure Money as owned entity (value object)
            entity.OwnsOne(e => e.Price, price =>
            {
                price.Property(p => p.Amount).HasColumnName("PriceAmount").HasColumnType("decimal(18,2)").IsRequired();
                price.Property(p => p.Currency).HasColumnName("PriceCurrency").HasMaxLength(10).IsRequired();
            });

            // Configure CardCondition as owned entity (value object)
            entity.OwnsOne(e => e.Condition, condition =>
            {
                condition.Property(c => c.Grade).HasColumnName("ConditionGrade").HasMaxLength(50).IsRequired();
                condition.Property(c => c.Description).HasColumnName("ConditionDescription").HasMaxLength(500);
            });

            entity.HasIndex(e => e.SellerId);
            entity.HasIndex(e => e.TradingCardId);
            entity.HasIndex(e => e.Status);
        });

        // Configure Order entity
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.BuyerId).IsRequired();
            entity.Property(e => e.Status).IsRequired().HasConversion<int>();
            entity.Property(e => e.ShippingAddress).IsRequired().HasMaxLength(500);
            entity.Property(e => e.OrderDate).IsRequired();

            // Configure Money as owned entity
            entity.OwnsOne(e => e.TotalAmount, total =>
            {
                total.Property(t => t.Amount).HasColumnName("TotalAmount").HasColumnType("decimal(18,2)").IsRequired();
                total.Property(t => t.Currency).HasColumnName("Currency").HasMaxLength(10).IsRequired();
            });

            // Configure one-to-many relationship with OrderItems
            entity.HasMany(e => e.Items)
                  .WithOne()
                  .HasForeignKey("OrderId")
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.BuyerId);
            entity.HasIndex(e => e.Status);
        });

        // Configure OrderItem entity
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ListingId).IsRequired();
            entity.Property(e => e.Quantity).IsRequired();

            // Configure Money as owned entity
            entity.OwnsOne(e => e.UnitPrice, unitPrice =>
            {
                unitPrice.Property(p => p.Amount).HasColumnName("UnitPriceAmount").HasColumnType("decimal(18,2)").IsRequired();
                unitPrice.Property(p => p.Currency).HasColumnName("UnitPriceCurrency").HasMaxLength(10).IsRequired();
            });

            entity.OwnsOne(e => e.Subtotal, subtotal =>
            {
                subtotal.Property(s => s.Amount).HasColumnName("SubtotalAmount").HasColumnType("decimal(18,2)").IsRequired();
                subtotal.Property(s => s.Currency).HasColumnName("SubtotalCurrency").HasMaxLength(10).IsRequired();
            });

            entity.HasIndex(e => e.ListingId);
        });
    }
}

