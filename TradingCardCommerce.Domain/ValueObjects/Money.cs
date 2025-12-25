using TradingCardCommerce.Domain.Common;

namespace TradingCardCommerce.Domain.ValueObjects;

/// <summary>
/// Money Value Object - represents monetary amounts in the domain.
/// 
/// DDD PRINCIPLE: Value Object
/// ===========================
/// Value Objects are immutable objects defined by their attributes, NOT by identity.
/// 
/// Key Characteristics:
/// 1. IMMUTABLE: Once created, cannot be changed (create new instance instead)
/// 2. NO IDENTITY: Two Money objects with same amount and currency are EQUAL
/// 3. VALIDATION: Always in valid state (amount >= 0, currency not empty)
/// 4. BEHAVIOR: Can have methods (Add, Subtract, Multiply)
/// 
/// Why Use Value Objects Instead of Primitives?
/// =============================================
/// Problem with primitives:
/// - decimal price = 100.50m; // What currency? USD? EUR? Missing context!
/// - Can accidentally mix currencies: price1 + price2 (USD + EUR = invalid!)
/// 
/// Solution with Value Objects:
/// - Money price = Money.Create(100.50m, "USD"); // Clear and type-safe
/// - price1.Add(price2) // Validates currencies match before adding
/// 
/// Problems This Solves:
/// 1. Type Safety: Amount and currency always together (cannot have amount without currency)
/// 2. Validation: Cannot create invalid Money (negative amount, empty currency)
/// 3. Business Logic: Currency conversion, addition rules enforced
/// 4. Immutability: Prevents accidental modifications
/// 5. Equality: Two $100 USD are equal (value equality, not reference equality)
/// 
/// Example:
/// - Money.Create(100, "USD") == Money.Create(100, "USD") // TRUE (value equality)
/// - Money.Create(100, "USD") != Money.Create(100, "EUR") // TRUE (different currency)
/// </summary>
public class Money : ValueObject
{
    /// <summary>
    /// Amount in the specified currency.
    /// </summary>
    public decimal Amount { get; private set; }

    /// <summary>
    /// Currency code (e.g., USD, EUR, GBP).
    /// </summary>
    public string Currency { get; private set; }

    /// <summary>
    /// Private constructor to enforce creation through factory methods.
    /// This ensures Money objects are always in a valid state.
    /// </summary>
    private Money(decimal amount, string currency)
    {
        if (amount < 0)
            throw new ArgumentException("Amount cannot be negative", nameof(amount));

        if (string.IsNullOrWhiteSpace(currency))
            throw new ArgumentException("Currency cannot be empty", nameof(currency));

        Amount = amount;
        Currency = currency;
    }

    /// <summary>
    /// Factory method to create a Money value object.
    /// Factory methods provide a controlled way to create value objects.
    /// </summary>
    public static Money Create(decimal amount, string currency = "USD")
    {
        return new Money(amount, currency);
    }

    /// <summary>
    /// Adds two Money objects if they have the same currency.
    /// 
    /// DDD PRINCIPLE: Value Objects with Behavior
    /// ===========================================
    /// Value Objects are NOT just data containers - they can have behavior!
    /// 
    /// Why This is Important:
    /// - Business rules (currency matching) enforced in the domain
    /// - Cannot accidentally add USD + EUR (would throw exception)
    /// - Returns NEW Money object (immutability - original unchanged)
    /// 
    /// Problems This Solves:
    /// 1. Business Rules: Currency matching enforced at domain level
    /// 2. Type Safety: Compiler prevents invalid operations
    /// 3. Immutability: Original Money object unchanged (returns new instance)
    /// 4. Encapsulation: Logic stays with the data it operates on
    /// 
    /// This demonstrates "Rich Domain Model" - objects have behavior, not just data.
    /// </summary>
    public Money Add(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot add {Currency} and {other.Currency}");

        return new Money(Amount + other.Amount, Currency);
    }

    /// <summary>
    /// Subtracts two Money objects if they have the same currency.
    /// </summary>
    public Money Subtract(Money other)
    {
        if (Currency != other.Currency)
            throw new InvalidOperationException($"Cannot subtract {Currency} and {other.Currency}");

        return new Money(Amount - other.Amount, Currency);
    }

    /// <summary>
    /// Multiplies Money by a factor.
    /// </summary>
    public Money Multiply(decimal factor)
    {
        return new Money(Amount * factor, Currency);
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Amount;
        yield return Currency;
    }

    public override string ToString()
    {
        return $"{Currency} {Amount:F2}";
    }
}

