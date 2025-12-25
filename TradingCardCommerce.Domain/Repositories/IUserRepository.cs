using TradingCardCommerce.Domain.Entities;

namespace TradingCardCommerce.Domain.Repositories;

/// <summary>
/// Repository interface for User aggregate.
/// 
/// DDD PRINCIPLE: Repository Pattern
/// ==================================
/// A repository abstracts data access, providing a collection-like interface for domain entities.
/// 
/// Key Points:
/// 1. Interface in Domain Layer: Domain defines WHAT it needs, not HOW
/// 2. Implementation in Infrastructure: Infrastructure provides HOW (EF Core, SQL, etc.)
/// 3. Collection-like Interface: Feels like working with in-memory collection
/// 4. Abstraction: Domain doesn't know about databases, SQL, EF Core, etc.
/// 
/// Why Use Repository Pattern?
/// ============================
/// Problem without repository:
/// - Domain layer depends on EF Core directly
/// - Hard to test (need database)
/// - Hard to swap data stores (SQLite to SQL Server)
/// - Business logic mixed with data access
/// 
/// Solution with repository:
/// - Domain defines interface (what it needs)
/// - Infrastructure implements it (how to get it)
/// - Easy to test (mock repository)
/// - Easy to swap implementations
/// 
/// Problems This Solves:
/// 1. Testability: Can mock repository for unit tests (no database needed)
/// 2. Flexibility: Can swap SQLite for SQL Server without changing domain
/// 3. Separation of Concerns: Domain doesn't know about data access
/// 4. Dependency Inversion: Domain defines contract, Infrastructure implements it
/// 5. Maintainability: Changes to data access don't affect domain logic
/// 
/// This follows the "Dependency Inversion Principle" - depend on abstractions, not concretions.
/// </summary>
public interface IUserRepository
{
    /// <summary>
    /// Gets a user by ID.
    /// </summary>
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a user by username.
    /// </summary>
    Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets a user by email.
    /// </summary>
    Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets all users.
    /// </summary>
    Task<IEnumerable<User>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds a new user.
    /// </summary>
    Task AddAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Updates an existing user.
    /// </summary>
    Task UpdateAsync(User user, CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes a user.
    /// </summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

