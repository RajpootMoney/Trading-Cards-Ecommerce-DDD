using Microsoft.EntityFrameworkCore;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;
using TradingCardCommerce.Infrastructure.Data;

namespace TradingCardCommerce.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Order aggregate.
/// </summary>
public class OrderRepository : IOrderRepository
{
    private readonly ApplicationDbContext _context;

    public OrderRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE:
        // 1. Use Include() to load related data in single query (prevents N+1 problem)
        // 2. AsNoTracking() for read-only queries
        // 3. This generates a JOIN query instead of multiple queries
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items) // Eager loading - prevents N+1 queries
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<Order>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE:
        // Include() loads related OrderItems in the same query
        // Without Include(): 1 query for orders + N queries for items (N+1 problem)
        // With Include(): 1 query with JOIN (efficient!)
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items) // Load related data in single query
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Order>> GetByBuyerIdAsync(Guid buyerId, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE:
        // 1. Filter in database (Where clause)
        // 2. Include related data (prevents N+1)
        // 3. AsNoTracking() for read-only
        // This generates optimized SQL with JOIN
        return await _context.Orders
            .AsNoTracking()
            .Include(o => o.Items)
            .Where(o => o.BuyerId == buyerId) // Database-level filtering
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Order order, CancellationToken cancellationToken = default)
    {
        await _context.Orders.AddAsync(order, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Order order, CancellationToken cancellationToken = default)
    {
        _context.Orders.Update(order);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: For delete, we need tracked entity
        // Query without AsNoTracking() to allow EF Core to track for deletion
        // Note: GetByIdAsync uses AsNoTracking(), so we query directly here
        var order = await _context.Orders
            .Include(o => o.Items) // Include related data if cascade delete is needed
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken); // No AsNoTracking() - need to track
        
        if (order != null)
        {
            _context.Orders.Remove(order);
            await _context.SaveChangesAsync(cancellationToken);
        }
        
        // ALTERNATIVE (EF Core 7+): More efficient - executes DELETE SQL directly
        // Note: This requires cascade delete configured in DbContext
        // await _context.Orders
        //     .Where(o => o.Id == id)
        //     .ExecuteDeleteAsync(cancellationToken);
    }
}

