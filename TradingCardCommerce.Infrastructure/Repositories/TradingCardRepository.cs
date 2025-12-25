using Microsoft.EntityFrameworkCore;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;
using TradingCardCommerce.Infrastructure.Data;

namespace TradingCardCommerce.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for TradingCard entity.
/// </summary>
public class TradingCardRepository : ITradingCardRepository
{
    private readonly ApplicationDbContext _context;

    public TradingCardRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<TradingCard?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: AsNoTracking() for read-only queries
        return await _context.TradingCards
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);
    }

    public async Task<IEnumerable<TradingCard>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: AsNoTracking() + ToListAsync()
        return await _context.TradingCards
            .AsNoTracking()
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<TradingCard>> GetByCardTypeAsync(string cardType, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: Filter in database before materializing
        // This generates: SELECT * FROM TradingCards WHERE CardType = @cardType
        // More efficient than loading all and filtering in memory
        return await _context.TradingCards
            .AsNoTracking()
            .Where(c => c.CardType == cardType) // Database-level filtering
            .ToListAsync(cancellationToken);
    }

    public async Task<IEnumerable<TradingCard>> GetBySetNameAsync(string setName, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: Filter in database
        return await _context.TradingCards
            .AsNoTracking()
            .Where(c => c.SetName == setName)
            .ToListAsync(cancellationToken);
    }

    public async Task AddAsync(TradingCard card, CancellationToken cancellationToken = default)
    {
        await _context.TradingCards.AddAsync(card, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(TradingCard card, CancellationToken cancellationToken = default)
    {
        _context.TradingCards.Update(card);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        // LINQ BEST PRACTICE: For delete, we need tracked entity
        // Query without AsNoTracking() to allow EF Core to track for deletion
        var card = await _context.TradingCards
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken); // No AsNoTracking() - need to track
        
        if (card != null)
        {
            _context.TradingCards.Remove(card);
            await _context.SaveChangesAsync(cancellationToken);
        }
        
        // ALTERNATIVE (EF Core 7+): More efficient - executes DELETE SQL directly
        // await _context.TradingCards
        //     .Where(c => c.Id == id)
        //     .ExecuteDeleteAsync(cancellationToken);
    }
}

