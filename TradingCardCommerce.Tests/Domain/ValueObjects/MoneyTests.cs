using FluentAssertions;
using TradingCardCommerce.Domain.ValueObjects;
using Xunit;

namespace TradingCardCommerce.Tests.Domain.ValueObjects;

/// <summary>
/// Unit Tests for Money Value Object
/// ==================================
/// 
/// VALUE OBJECT TESTING:
/// ====================
/// 
/// Value Objects are immutable and defined by their attributes.
/// Testing value objects ensures:
/// - Immutability is maintained
/// - Value equality works correctly
/// - Operations (Add, Subtract, Multiply) work correctly
/// 
/// WHAT TO TEST IN VALUE OBJECTS:
/// ==============================
/// 1. Creation with valid data
/// 2. Immutability (can't change after creation)
/// 3. Value equality (two objects with same values are equal)
/// 4. Operations (Add, Subtract, Multiply)
/// 5. Invalid data handling
/// </summary>
public class MoneyTests
{
    /// <summary>
    /// Test: Creating money with valid data should succeed
    /// ====================================================
    /// 
    /// TEST SCENARIO:
    /// - Valid amount and currency
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Money object should be created
    /// - Properties should be set correctly
    /// </summary>
    [Fact]
    public void Create_ValidData_ReturnsMoney()
    {
        // ARRANGE & ACT
        var money = Money.Create(100m, "USD");

        // ASSERT
        money.Should().NotBeNull();
        money.Amount.Should().Be(100m);
        money.Currency.Should().Be("USD");
    }

    /// <summary>
    /// Test: Two money objects with same values should be equal
    /// =========================================================
    /// 
    /// TEST SCENARIO:
    /// - Create two Money objects with same amount and currency
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Objects should be equal (value equality)
    /// 
    /// WHY TEST THIS?
    /// - Value Objects are compared by value, not reference
    /// - Two USD 100 objects should be considered equal
    /// </summary>
    [Fact]
    public void Equals_SameValues_ReturnsTrue()
    {
        // ARRANGE
        var money1 = Money.Create(100m, "USD");
        var money2 = Money.Create(100m, "USD");

        // ACT & ASSERT
        // VALUE OBJECT EQUALITY: Compare by value, not reference
        money1.Should().Be(money2);
        money1.Equals(money2).Should().BeTrue();
        (money1 == money2).Should().BeTrue();
    }

    /// <summary>
    /// Test: Two money objects with different values should not be equal
    /// ==================================================================
    /// 
    /// TEST SCENARIO:
    /// - Create two Money objects with different amounts
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Objects should not be equal
    /// </summary>
    [Fact]
    public void Equals_DifferentAmounts_ReturnsFalse()
    {
        // ARRANGE
        var money1 = Money.Create(100m, "USD");
        var money2 = Money.Create(200m, "USD");

        // ACT & ASSERT
        money1.Should().NotBe(money2);
        (money1 != money2).Should().BeTrue();
    }

    /// <summary>
    /// Test: Adding two money objects should return new money object
    /// ===============================================================
    /// 
    /// TEST SCENARIO:
    /// - Add two Money objects with same currency
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should return new Money object with sum of amounts
    /// - Original objects should not change (immutability)
    /// </summary>
    [Fact]
    public void Add_SameCurrency_ReturnsNewMoney()
    {
        // ARRANGE
        var money1 = Money.Create(100m, "USD");
        var money2 = Money.Create(50m, "USD");

        // ACT
        var result = money1.Add(money2);

        // ASSERT
        result.Amount.Should().Be(150m);
        result.Currency.Should().Be("USD");

        // IMMUTABILITY: Original objects should not change
        money1.Amount.Should().Be(100m);
        money2.Amount.Should().Be(50m);
    }

    /// <summary>
    /// Test: Adding money with different currencies should throw exception
    /// ====================================================================
    /// 
    /// TEST SCENARIO:
    /// - Try to add USD and EUR
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should throw InvalidOperationException
    /// 
    /// WHY TEST THIS?
    /// - Business rule: Can't add different currencies
    /// - Prevents invalid operations
    /// </summary>
    [Fact]
    public void Add_DifferentCurrencies_ThrowsException()
    {
        // ARRANGE
        var usd = Money.Create(100m, "USD");
        var eur = Money.Create(50m, "EUR");

        // ACT & ASSERT
        Action act = () => usd.Add(eur);

        // The exception message is "Cannot add USD and EUR"
        // We just verify that an exception is thrown
        act.Should().Throw<InvalidOperationException>();
    }

    /// <summary>
    /// Test: Subtracting money should return new money object
    /// ======================================================
    /// 
    /// TEST SCENARIO:
    /// - Subtract one Money object from another
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should return new Money object with difference
    /// </summary>
    [Fact]
    public void Subtract_SameCurrency_ReturnsNewMoney()
    {
        // ARRANGE
        var money1 = Money.Create(100m, "USD");
        var money2 = Money.Create(30m, "USD");

        // ACT
        var result = money1.Subtract(money2);

        // ASSERT
        result.Amount.Should().Be(70m);
        result.Currency.Should().Be("USD");
    }

    /// <summary>
    /// Test: Multiplying money should return new money object
    /// =======================================================
    /// 
    /// TEST SCENARIO:
    /// - Multiply Money by a factor
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should return new Money object with multiplied amount
    /// </summary>
    [Fact]
    public void Multiply_ValidFactor_ReturnsNewMoney()
    {
        // ARRANGE
        var money = Money.Create(100m, "USD");
        var factor = 1.5m;

        // ACT
        var result = money.Multiply(factor);

        // ASSERT
        result.Amount.Should().Be(150m);
        result.Currency.Should().Be("USD");

        // IMMUTABILITY: Original should not change
        money.Amount.Should().Be(100m);
    }
}

