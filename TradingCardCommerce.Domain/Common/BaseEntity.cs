namespace TradingCardCommerce.Domain.Common;

/// <summary>
/// Base entity class following DDD principles.
/// All domain entities inherit from this class to ensure consistency.
/// This implements the Entity pattern from DDD - entities have identity and lifecycle.
/// </summary>
public abstract class BaseEntity
{
    /// <summary>
    /// Unique identifier for the entity.
    /// In DDD, entities are identified by their ID, not by their attributes.
    /// </summary>
    public Guid Id { get; protected set; } = Guid.NewGuid();

    /// <summary>
    /// Timestamp when the entity was created.
    /// Useful for auditing and tracking entity lifecycle.
    /// </summary>
    public DateTime CreatedAt { get; protected set; } = DateTime.UtcNow;

    /// <summary>
    /// Timestamp when the entity was last updated.
    /// Tracks modifications for audit purposes.
    /// </summary>
    public DateTime? UpdatedAt { get; protected set; }

    /// <summary>
    /// Protected method to update the UpdatedAt timestamp.
    /// This ensures encapsulation - only the entity itself can update its timestamp.
    /// </summary>
    protected void SetUpdatedAt()
    {
        UpdatedAt = DateTime.UtcNow;
    }
}

