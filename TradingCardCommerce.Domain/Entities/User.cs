using TradingCardCommerce.Domain.Common;

namespace TradingCardCommerce.Domain.Entities;

/// <summary>
/// User Aggregate Root - represents a user in the trading card marketplace.
/// 
/// DDD PRINCIPLE: Aggregate Root
/// ==============================
/// An Aggregate Root is the main entity in an aggregate (a cluster of related entities).
/// It's the ONLY entry point to access entities within the aggregate.
/// 
/// Why User is an Aggregate Root:
/// - User controls its own state (balance, ratings, profile)
/// - User enforces business rules (e.g., cannot deduct more than balance)
/// - Other entities reference User by ID, not by direct reference
/// 
/// Problems This Solves:
/// 1. Data Consistency: All user-related operations go through User, ensuring consistency
/// 2. Transaction Boundaries: Defines what should be updated atomically
/// 3. Encapsulation: Hides internal structure, only exposes necessary operations
/// 4. Concurrency: Reduces conflicts by limiting access points
/// 
/// Example: To update user balance, you MUST go through User.DeductFunds() method,
/// which enforces the business rule "balance cannot go negative".
/// </summary>
public class User : BaseEntity
{
    /// <summary>
    /// Username - must be unique in the system.
    /// </summary>
    public string Username { get; private set; }

    /// <summary>
    /// Email address - used for authentication and communication.
    /// </summary>
    public string Email { get; private set; }

    /// <summary>
    /// User's full name.
    /// </summary>
    public string FullName { get; private set; }

    /// <summary>
    /// User's account balance - how much money they have available.
    /// </summary>
    public decimal Balance { get; private set; }

    /// <summary>
    /// User's rating as a seller (0-5 stars).
    /// </summary>
    public decimal SellerRating { get; private set; }

    /// <summary>
    /// Number of ratings received.
    /// </summary>
    public int RatingCount { get; private set; }

    /// <summary>
    /// User's password hash - stored securely, never as plain text.
    /// Used for authentication.
    /// </summary>
    public string PasswordHash { get; private set; }

    /// <summary>
    /// User's role in the system (e.g., "Buyer", "Seller", "Admin").
    /// 
    /// AUTHENTICATION & AUTHORIZATION: Role-Based Access Control (RBAC)
    /// =================================================================
    /// Roles define what a user CAN DO in the system.
    /// 
    /// Common Roles:
    /// - "Buyer": Can purchase cards, view listings
    /// - "Seller": Can create listings, manage their own listings
    /// - "Admin": Can manage all listings, users, system settings
    /// 
    /// Why Use Roles?
    /// - Simplifies permission management (group users by role)
    /// - Easy to check: if (user.Role == "Admin") { allow }
    /// - Scalable: Add new roles without changing code structure
    /// 
    /// Problems This Solves:
    /// 1. Access Control: Different users have different permissions
    /// 2. Security: Prevents unauthorized access to sensitive operations
    /// 3. Maintainability: Centralized role management
    /// 4. Flexibility: Easy to add new roles as business grows
    /// </summary>
    public string Role { get; private set; }

    /// <summary>
    /// Private constructor to enforce creation through factory methods.
    /// 
    /// DDD PRINCIPLE: Factory Method Pattern
    /// =====================================
    /// Factory methods provide a controlled way to create domain entities.
    /// 
    /// Why Use Factory Methods:
    /// - Ensures entities are ALWAYS in a valid state when created
    /// - Encapsulates complex construction logic
    /// - Validates inputs before creating the entity
    /// - Prevents invalid entities from being created
    /// 
    /// Problems This Solves:
    /// 1. Invariant Enforcement: Cannot create User with empty username/email
    /// 2. Validation: All validation happens at creation time
    /// 3. Consistency: All Users created the same way
    /// 4. Encapsulation: Hides internal construction details
    /// 
    /// Without factory method, someone could do: new User("", "", "") - invalid!
    /// With factory method: User.Create("", "", "") - throws exception - safe!
    /// </summary>
    private User(string username, string email, string fullName, string passwordHash, string role)
    {
        if (string.IsNullOrWhiteSpace(username))
            throw new ArgumentException("Username cannot be empty", nameof(username));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be empty", nameof(email));
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name cannot be empty", nameof(fullName));
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash cannot be empty", nameof(passwordHash));
        if (string.IsNullOrWhiteSpace(role))
            throw new ArgumentException("Role cannot be empty", nameof(role));

        Username = username;
        Email = email;
        FullName = fullName;
        PasswordHash = passwordHash;
        Role = role;
        Balance = 0;
        SellerRating = 0;
        RatingCount = 0;
    }

    /// <summary>
    /// Factory method to create a new User.
    /// Factory methods encapsulate the creation logic and ensure valid state.
    /// </summary>
    public static User Create(string username, string email, string fullName, string passwordHash, string role = "Buyer")
    {
        return new User(username, email, fullName, passwordHash, role);
    }

    /// <summary>
    /// Adds funds to the user's account.
    /// This is a domain method that enforces business rules.
    /// </summary>
    public void AddFunds(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive", nameof(amount));

        Balance += amount;
        SetUpdatedAt();
    }

    /// <summary>
    /// Deducts funds from the user's account.
    /// 
    /// DDD PRINCIPLE: Encapsulation & Invariants
    /// ==========================================
    /// This method encapsulates the business rule: "User balance cannot go negative"
    /// 
    /// Why This is Important:
    /// - Business rules are enforced at the domain level, not in application layer
    /// - The entity protects its own state
    /// - Cannot bypass the rule by directly setting Balance property (it's private)
    /// 
    /// Problems This Solves:
    /// 1. Data Integrity: Balance can never be negative (invariant maintained)
    /// 2. Business Rules: Rules enforced where they belong (in the domain)
    /// 3. Bug Prevention: Impossible to accidentally create invalid state
    /// 4. Single Source of Truth: Rule defined once, used everywhere
    /// 
    /// This is called "Protecting Invariants" - ensuring the entity is always valid.
    /// </summary>
    public void DeductFunds(decimal amount)
    {
        if (amount <= 0)
            throw new ArgumentException("Amount must be positive", nameof(amount));
        if (Balance < amount)
            throw new InvalidOperationException("Insufficient funds");

        Balance -= amount;
        SetUpdatedAt();
    }

    /// <summary>
    /// Updates the seller rating when a buyer rates a purchase.
    /// </summary>
    public void AddRating(decimal rating)
    {
        if (rating < 0 || rating > 5)
            throw new ArgumentException("Rating must be between 0 and 5", nameof(rating));

        // Calculate new average rating
        var totalRating = SellerRating * RatingCount + rating;
        RatingCount++;
        SellerRating = totalRating / RatingCount;
        SetUpdatedAt();
    }

    /// <summary>
    /// Updates user information.
    /// </summary>
    public void UpdateProfile(string fullName, string email)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name cannot be empty", nameof(fullName));
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email cannot be empty", nameof(email));

        FullName = fullName;
        Email = email;
        SetUpdatedAt();
    }
}

