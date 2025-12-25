using Microsoft.EntityFrameworkCore;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;
using TradingCardCommerce.Infrastructure.Data;

namespace TradingCardCommerce.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Listing aggregate.
/// </summary>
public class ListingRepository : IListingRepository
{
    private readonly ApplicationDbContext _context;

    public ListingRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: AsNoTracking() for read-only queries
        // Note: If you need to update this entity, remove AsNoTracking()
        return await _context.Listings
            .AsNoTracking() // Don't track - improves performance
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<Listing>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE:
        // 1. AsNoTracking() - Don't track entities (read-only)
        // 2. ToListAsync() - Materialize query (executes SQL)
        // 3. CancellationToken - Support cancellation
        return await _context.Listings
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Listing>> GetBySellerIdAsync(Guid sellerId, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE:
        // 1. Filter in database (Where clause) - more efficient than in-memory
        // 2. AsNoTracking() - Don't track entities
        // 3. Materialize with ToListAsync() - Executes optimized SQL query
        return await _context.Listings
            .AsNoTracking()
            .Where(l => l.SellerId == sellerId) // Filter in database, not in memory
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Listing>> GetByTradingCardIdAsync(Guid tradingCardId, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: Filter in database with Where() before materializing
        return await _context.Listings
            .AsNoTracking()
            .Where(l => l.TradingCardId == tradingCardId)
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<Listing>> GetActiveListingsAsync(CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: 
        // Filter in database - SQL WHERE clause is more efficient than in-memory filtering
        // This generates: SELECT * FROM Listings WHERE Status = 1
        // Instead of: SELECT * FROM Listings (then filter in memory)
        return await _context.Listings
            .AsNoTracking()
            .Where(l => l.Status == ListingStatus.Active) // Database-level filtering
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        await _context.Listings.AddAsync(listing, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default)
    {
        _context.Listings.Update(listing);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: For delete, we need tracked entity
        // Query without AsNoTracking() to allow EF Core to track for deletion
        var listing = await _context.Listings
            .FirstOrDefaultAsync(l => l.Id == id, cancellationToken); // No AsNoTracking() - need to track
        
        if (listing != null)
        {
            _context.Listings.Remove(listing);
            await _context.SaveChangesAsync(cancellationToken);
        }
        
        // ALTERNATIVE (EF Core 7+): More efficient - executes DELETE SQL directly
        // await _context.Listings
        //     .Where(l => l.Id == id)
        //     .ExecuteDeleteAsync(cancellationToken);
    }
}

