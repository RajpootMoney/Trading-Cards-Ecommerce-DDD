using TradingCardCommerce.Domain.Entities;

namespace TradingCardCommerce.Domain.Repositories;

/// <summary>
/// Repository interface for Listing aggregate.
/// </summary>
public interface IListingRepository
{
    Task<Listing?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<Listing>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Listing>> GetBySellerIdAsync(Guid sellerId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Listing>> GetByTradingCardIdAsync(Guid tradingCardId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Listing>> GetActiveListingsAsync(CancellationToken cancellationToken = default);
    Task AddAsync(Listing listing, CancellationToken cancellationToken = default);
    Task UpdateAsync(Listing listing, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

