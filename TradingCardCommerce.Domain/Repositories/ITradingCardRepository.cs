using TradingCardCommerce.Domain.Entities;

namespace TradingCardCommerce.Domain.Repositories;

/// <summary>
/// Repository interface for TradingCard entity.
/// </summary>
public interface ITradingCardRepository
{
    Task<TradingCard?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IEnumerable<TradingCard>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<TradingCard>> GetByCardTypeAsync(string cardType, CancellationToken cancellationToken = default);
    Task<IEnumerable<TradingCard>> GetBySetNameAsync(string setName, CancellationToken cancellationToken = default);
    Task AddAsync(TradingCard card, CancellationToken cancellationToken = default);
    Task UpdateAsync(TradingCard card, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}

