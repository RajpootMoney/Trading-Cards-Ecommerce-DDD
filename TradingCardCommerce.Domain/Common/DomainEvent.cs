namespace TradingCardCommerce.Domain.Common;

/// <summary>
/// Base class for domain events.
/// 
/// DDD PRINCIPLE: Domain Events
/// =============================
/// Domain Events represent something important that happened in the domain.
/// They allow aggregates to communicate without tight coupling.
/// 
/// Key Characteristics:
/// 1. Immutable: Once created, cannot be changed
/// 2. Past Tense: Represents something that ALREADY happened (OrderPlaced, not PlaceOrder)
/// 3. Named Clearly: Uses domain language (OrderPlaced, not OrderCreated)
/// 4. Contains Context: Has all data needed to handle the event
/// 
/// Why Use Domain Events?
/// ======================
/// Problem without events:
/// - Order needs to notify inventory, send email, update analytics
/// - Order would need direct references to all these services (tight coupling)
/// - Hard to test, hard to add new features
/// 
/// Solution with events:
/// - Order raises OrderPlacedEvent
/// - Other parts of system subscribe to event
/// - Order doesn't know who's listening (loose coupling)
/// 
/// Problems This Solves:
/// 1. Loose Coupling: Aggregates don't need direct references to each other
/// 2. Extensibility: Easy to add new handlers (just subscribe to event)
/// 3. Testability: Can test Order without email/inventory services
/// 4. Eventual Consistency: Allows async processing of side effects
/// 5. Audit Trail: Can log all important domain occurrences
/// 6. Integration: Can trigger external system notifications
/// 
/// Example Flow:
/// 1. Order.Place() is called
/// 2. Order raises OrderPlacedEvent
/// 3. Event handler sends email notification
/// 4. Event handler updates inventory
/// 5. Event handler sends to message queue
/// 
/// Order doesn't know about any of these - it just raises the event!
/// </summary>
public abstract class DomainEvent
{
    /// <summary>
    /// When the event occurred.
    /// </summary>
    public DateTime OccurredOn { get; protected set; } = DateTime.UtcNow;

    /// <summary>
    /// Unique identifier for the event.
    /// </summary>
    public Guid EventId { get; protected set; } = Guid.NewGuid();
}

