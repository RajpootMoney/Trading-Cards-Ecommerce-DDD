using MediatR;
using TradingCardCommerce.Application.DTOs;

namespace TradingCardCommerce.Application.Commands;

/// <summary>
/// Command to create a new user.
/// 
/// DDD/CQRS PRINCIPLE: Command Pattern
/// ===================================
/// Commands represent operations that CHANGE STATE in the system.
/// 
/// Key Characteristics:
/// 1. Intent: Represents user's INTENT (CreateUser, not GetUser)
/// 2. Past Tense: Named as action (CreateUser, PlaceOrder)
/// 3. Returns Result: Usually returns created/updated entity or success
/// 4. Side Effects: Changes system state (creates user in database)
/// 
/// CQRS (Command Query Responsibility Segregation):
/// ===============================================
/// Separates READ operations (Queries) from WRITE operations (Commands).
/// 
/// Commands (Write):
/// - Change state
/// - Can have side effects
/// - Usually return created/updated entity
/// - Example: CreateUserCommand, PlaceOrderCommand
/// 
/// Queries (Read):
/// - Don't change state
/// - No side effects
/// - Return data
/// - Example: GetAllUsersQuery, GetUserByIdQuery
/// 
/// Why Separate Commands and Queries?
/// ==================================
/// Problems without CQRS:
/// - Same model for reads and writes (compromises both)
/// - Hard to optimize reads separately
/// - Complex queries affect write performance
/// 
/// Benefits with CQRS:
/// 1. Scalability: Can scale reads and writes independently
/// 2. Performance: Optimize read models separately (denormalized views)
/// 3. Complexity Management: Clear separation of concerns
/// 4. Flexibility: Can use different data stores for reads vs writes
/// 5. Security: Different permissions for reads vs writes
/// 
/// This command will be handled by CreateUserCommandHandler.
/// </summary>
public class CreateUserCommand : IRequest<UserDto>
{
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
}

