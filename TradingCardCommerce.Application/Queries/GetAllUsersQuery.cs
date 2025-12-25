using MediatR;
using TradingCardCommerce.Application.DTOs;

namespace TradingCardCommerce.Application.Queries;

/// <summary>
/// Query to get all users.
/// 
/// DDD/CQRS PRINCIPLE: Query Pattern
/// ==================================
/// Queries represent READ operations that DON'T CHANGE STATE.
/// 
/// Key Characteristics:
/// 1. No Side Effects: Querying users doesn't modify anything
/// 2. Idempotent: Can run multiple times with same result
/// 3. Returns Data: Returns DTOs (Data Transfer Objects), not domain entities
/// 4. Optimized for Reading: Can use denormalized views, caching, etc.
/// 
/// Why Separate Queries from Commands?
/// ===================================
/// 1. Performance: Can optimize reads independently (indexes, caching, read replicas)
/// 2. Scalability: Can scale read databases separately
/// 3. Simplicity: Query handlers are simpler (just read and return)
/// 4. Security: Different permissions for reading vs writing
/// 5. Caching: Can cache query results without affecting writes
/// 
/// This query will be handled by GetAllUsersQueryHandler.
/// </summary>
public class GetAllUsersQuery : IRequest<IEnumerable<UserDto>>
{
}

