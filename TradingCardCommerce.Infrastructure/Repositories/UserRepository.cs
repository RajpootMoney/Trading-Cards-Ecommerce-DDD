using Microsoft.EntityFrameworkCore;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;
using TradingCardCommerce.Infrastructure.Data;

namespace TradingCardCommerce.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for User aggregate.
/// This implements the repository pattern from DDD.
/// Repositories abstract data access and provide a collection-like interface.
/// The implementation uses Entity Framework Core for data access.
/// </summary>
public class UserRepository : IUserRepository
{
    private readonly ApplicationDbContext _context;

    public UserRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: Use AsNoTracking() for read-only queries
        // This improves performance by not tracking entity changes
        // Only use tracking when you need to update the entity
        return await _context.Users
            .AsNoTracking() // Don't track - improves performance for read operations
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken);
    }

    public async Task<User?> GetByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: AsNoTracking() for read-only queries
        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Username == username, cancellationToken);
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: AsNoTracking() for read-only queries
        return await _context.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Email == email, cancellationToken);
    }

    public async Task<IEnumerable<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: 
        // 1. Use AsNoTracking() for read-only queries (no updates needed)
        // 2. Use ToListAsync() to materialize query (executes SQL)
        // 3. Always pass CancellationToken for cancellation support
        return await _context.Users
            .AsNoTracking() // Critical: Don't track entities we won't update
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(User user, CancellationToken cancellationToken = default)
    {
        await _context.Users.AddAsync(user, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        _context.Users.Update(user);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE:
        // For delete operations, we need the tracked entity
        // So we query WITHOUT AsNoTracking() to allow EF Core to track it
        // Alternative: Use ExecuteDeleteAsync() for better performance (EF Core 7+)
        var user = await _context.Users
            .FirstOrDefaultAsync(u => u.Id == id, cancellationToken); // No AsNoTracking() - need to track for delete
        
        if (user != null)
        {
            _context.Users.Remove(user);
            await _context.SaveChangesAsync(cancellationToken);
        }
        
        // ALTERNATIVE (EF Core 7+): More efficient for delete by ID
        // await _context.Users
        //     .Where(u => u.Id == id)
        //     .ExecuteDeleteAsync(cancellationToken); // Executes DELETE SQL directly
    }
}

