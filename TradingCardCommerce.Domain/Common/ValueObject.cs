namespace TradingCardCommerce.Domain.Common;

/// <summary>
/// Base class for Value Objects in DDD.
/// Value Objects are immutable objects defined by their attributes rather than identity.
/// They have no identity and are compared by value equality.
/// Examples: Money, Address, CardCondition
/// </summary>
public abstract class ValueObject
{
    /// <summary>
    /// Determines equality based on value comparison.
    /// Value Objects are equal if all their attributes are equal.
    /// </summary>
    protected abstract IEnumerable<object> GetEqualityComponents();

    public override bool Equals(object? obj)
    {
        if (obj == null || obj.GetType() != GetType())
            return false;

        var other = (ValueObject)obj;
        return GetEqualityComponents().SequenceEqual(other.GetEqualityComponents());
    }

    public override int GetHashCode()
    {
        return GetEqualityComponents()
            .Select(x => x?.GetHashCode() ?? 0)
            .Aggregate((x, y) => x ^ y);
    }

    public static bool operator ==(ValueObject? left, ValueObject? right)
    {
        if (ReferenceEquals(left, right))
            return true;

        if (left is null || right is null)
            return false;

        return left.Equals(right);
    }

    public static bool operator !=(ValueObject? left, ValueObject? right)
    {
        return !(left == right);
    }
}

