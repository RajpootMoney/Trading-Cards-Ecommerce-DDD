# Domain-Driven Design (DDD) Principles Explained

This document explains the DDD principles used in this application and the problems they solve.

## 1. Aggregate Roots

### What is an Aggregate Root?
An Aggregate Root is the main entity in an aggregate (a cluster of related entities) that controls access to all entities within that aggregate. It's the only entry point to the aggregate.

### Where Used:
- `User` - Aggregate Root for user-related operations
- `Listing` - Aggregate Root for listing operations
- `Order` - Aggregate Root for order operations

### Problems Solved:
1. **Data Consistency**: Ensures all related entities are modified together, maintaining business invariants
2. **Transaction Boundaries**: Defines what should be updated atomically
3. **Encapsulation**: Hides internal structure, only exposing necessary operations
4. **Concurrency Control**: Reduces conflicts by limiting access points

### Example:
```csharp
// User is an Aggregate Root - it controls access to user-related data
public class User : BaseEntity
{
    // Only User can modify its balance - maintains consistency
    public void DeductFunds(decimal amount) { ... }
}
```

---

## 2. Entities vs Value Objects

### Entities
- **Have Identity**: Identified by their ID, not their attributes
- **Mutable**: Can change over time while maintaining the same identity
- **Example**: `User`, `TradingCard`, `Order`

### Value Objects
- **No Identity**: Defined by their attributes, not an ID
- **Immutable**: Once created, cannot be changed (create new instance instead)
- **Example**: `Money`, `CardCondition`

### Problems Solved:
1. **Immutability**: Prevents accidental modifications
2. **Type Safety**: Ensures related data stays together (e.g., amount + currency)
3. **Validation**: Can enforce business rules at creation time
4. **Equality**: Two value objects with same values are equal

### Example:
```csharp
// Money is a Value Object - immutable, defined by amount + currency
public class Money : ValueObject
{
    // Cannot be modified after creation
    public decimal Amount { get; private set; }
    public string Currency { get; private set; }
    
    // Two Money objects with same amount and currency are equal
}
```

---

## 3. Repository Pattern

### What is it?
A repository abstracts data access, providing a collection-like interface for domain entities. It separates business logic from data access concerns.

### Where Used:
- `IUserRepository`, `IListingRepository`, `IOrderRepository`, etc.

### Problems Solved:
1. **Testability**: Easy to mock repositories for unit testing
2. **Flexibility**: Can swap data access implementations (SQLite, SQL Server, etc.)
3. **Separation of Concerns**: Domain layer doesn't know about databases
4. **Dependency Inversion**: Domain defines interfaces, Infrastructure implements them

### Example:
```csharp
// Domain layer defines the interface (what we need)
public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);
}

// Infrastructure layer implements it (how we get it)
public class UserRepository : IUserRepository
{
    // Uses EF Core, but domain doesn't know that
}
```

---

## 4. Factory Methods

### What is it?
Factory methods provide a controlled way to create domain entities, ensuring they're always in a valid state.

### Where Used:
- `User.Create()`, `Listing.Create()`, `Order.Create()`, `Money.Create()`

### Problems Solved:
1. **Invariant Enforcement**: Ensures entities are always valid when created
2. **Encapsulation**: Hides complex construction logic
3. **Validation**: Can validate inputs before creating the entity
4. **Consistency**: All entities created the same way

### Example:
```csharp
// Factory method ensures User is always valid
public static User Create(string username, string email, string fullName)
{
    // Validates inputs before creating
    if (string.IsNullOrWhiteSpace(username))
        throw new ArgumentException("Username cannot be empty");
    
    return new User(username, email, fullName);
}
```

---

## 5. Domain Events

### What is it?
Domain events represent something important that happened in the domain. They allow aggregates to communicate without tight coupling.

### Where Used:
- `OrderPlacedEvent`, `ListingCreatedEvent`

### Problems Solved:
1. **Loose Coupling**: Aggregates don't need direct references to each other
2. **Eventual Consistency**: Allows async processing of side effects
3. **Audit Trail**: Can log all important domain occurrences
4. **Integration**: Can trigger external system notifications

### Example:
```csharp
// When order is placed, raise an event
public class OrderPlacedEvent : DomainEvent
{
    // Other parts of the system can react to this
    // without Order knowing about them
}
```

---

## 6. CQRS (Command Query Responsibility Segregation)

### What is it?
Separates read operations (Queries) from write operations (Commands). Commands change state, Queries only read.

### Where Used:
- Commands: `CreateUserCommand`, `PlaceOrderCommand`
- Queries: `GetAllUsersQuery`, `GetAllListingsQuery`

### Problems Solved:
1. **Scalability**: Can scale reads and writes independently
2. **Performance**: Optimize read models separately from write models
3. **Complexity Management**: Separates concerns clearly
4. **Flexibility**: Can use different data stores for reads vs writes

### Example:
```csharp
// Command - changes state
public class CreateUserCommand : IRequest<UserDto> { }

// Query - only reads
public class GetAllUsersQuery : IRequest<IEnumerable<UserDto>> { }
```

---

## 7. Domain Services (Implicit)

### What is it?
Operations that don't naturally belong to a single entity but are part of the domain logic.

### Problems Solved:
1. **Business Logic Location**: Where to put logic that spans multiple entities
2. **Reusability**: Share complex business logic across aggregates
3. **Encapsulation**: Keep domain logic in domain layer

---

## 8. Bounded Context

### What is it?
A boundary within which a particular domain model is valid. Different contexts can have different models for the same concept.

### In This Application:
- **Trading Card Commerce Context**: Our main bounded context
- Could have separate contexts: Inventory, Shipping, Payment, etc.

### Problems Solved:
1. **Model Clarity**: Each context has its own clear model
2. **Team Autonomy**: Different teams can work on different contexts
3. **Complexity Management**: Breaks large domain into manageable pieces

---

## 9. Ubiquitous Language

### What is it?
A common language used by developers and domain experts to describe the domain.

### Examples in This App:
- **Listing**: Not "Product" or "Item" - specifically a card listing
- **Trading Card**: Not just "Card" - emphasizes it's for trading
- **Seller/Buyer**: Clear roles in the domain

### Problems Solved:
1. **Communication**: Developers and business speak the same language
2. **Code Clarity**: Code reads like domain language
3. **Misunderstandings**: Reduces confusion about domain concepts

---

## 10. Encapsulation and Invariants

### What is it?
Entities protect their internal state and ensure business rules (invariants) are always maintained.

### Problems Solved:
1. **Data Integrity**: Cannot put entity in invalid state
2. **Business Rules**: Rules enforced at entity level
3. **Bug Prevention**: Prevents invalid operations

### Example:
```csharp
// User protects its balance - cannot go negative
public void DeductFunds(decimal amount)
{
    if (Balance < amount)
        throw new InvalidOperationException("Insufficient funds");
    // Only deducts if rule is satisfied
}
```

---

## Summary: Why DDD?

### Problems DDD Solves:
1. **Complex Business Logic**: Makes complex domains manageable
2. **Maintainability**: Code structure matches business structure
3. **Testability**: Clear boundaries make testing easier
4. **Team Collaboration**: Common language improves communication
5. **Long-term Evolution**: Easier to adapt as business changes
6. **Quality**: Enforces business rules at domain level

### When to Use DDD:
- ✅ Complex business domains
- ✅ Long-lived applications
- ✅ Multiple teams working on same codebase
- ✅ Business logic is core value
- ✅ Need for maintainability and testability

### When NOT to Use DDD:
- ❌ Simple CRUD applications
- ❌ Short-term projects
- ❌ Data-focused applications (not logic-focused)
- ❌ Small teams with simple requirements

