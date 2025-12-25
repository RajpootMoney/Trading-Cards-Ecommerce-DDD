using FluentAssertions;
using TradingCardCommerce.Domain.Entities;
using Xunit;

namespace TradingCardCommerce.Tests.Domain.Entities;

/// <summary>
/// Unit Tests for User Entity
/// ===========================
/// 
/// DOMAIN MODEL TESTING:
/// =====================
/// 
/// Domain entities contain business logic and enforce business rules.
/// Testing domain entities ensures:
/// - Business rules are enforced correctly
/// - Invariants are maintained
/// - Domain logic works as expected
/// 
/// WHAT TO TEST IN DOMAIN ENTITIES:
/// ================================
/// 1. Factory methods (Create)
/// 2. Business rule enforcement
/// 3. State transitions
/// 4. Value calculations
/// 5. Invariant violations
/// </summary>
public class UserTests
{
    /// <summary>
    /// Test: Creating a user with valid data should succeed
    /// ====================================================
    /// 
    /// TEST SCENARIO:
    /// - Valid username, email, full name, password hash, and role
    /// 
    /// EXPECTED BEHAVIOR:
    /// - User should be created successfully
    /// - All properties should be set correctly
    /// - Initial balance should be 0
    /// </summary>
    [Fact]
    public void Create_ValidData_ReturnsUser()
    {
        // ARRANGE
        var username = "testuser";
        var email = "test@example.com";
        var fullName = "Test User";
        var passwordHash = "hashedpassword";
        var role = "Buyer";

        // ACT
        var user = User.Create(username, email, fullName, passwordHash, role);

        // ASSERT
        user.Should().NotBeNull();
        user.Username.Should().Be(username);
        user.Email.Should().Be(email);
        user.FullName.Should().Be(fullName);
        user.PasswordHash.Should().Be(passwordHash);
        user.Role.Should().Be(role);
        user.Balance.Should().Be(0); // Initial balance should be 0
        user.SellerRating.Should().Be(0);
        user.RatingCount.Should().Be(0);
    }

    /// <summary>
    /// Test: Creating a user with null username should throw exception
    /// ===============================================================
    /// 
    /// TEST SCENARIO:
    /// - Username is null or empty
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should throw ArgumentException
    /// 
    /// WHY TEST THIS?
    /// - Domain entities should enforce invariants
    /// - Prevents invalid state
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NullOrEmptyUsername_ThrowsArgumentException(string? username)
    {
        // ACT & ASSERT
        // THEORY ATTRIBUTE: Run same test with different inputs
        // ====================================================
        // [Theory] allows running the same test with different data.
        // [InlineData] provides the test data.
        // This is more efficient than writing multiple [Fact] tests.
        Action act = () => User.Create(
            username!,
            "test@example.com",
            "Test User",
            "hashedpassword",
            "Buyer");

        act.Should().Throw<ArgumentException>()
            .WithMessage("*username*");
    }

    /// <summary>
    /// Test: Adding funds should increase balance
    /// =========================================
    /// 
    /// TEST SCENARIO:
    /// - User has initial balance
    /// - Add funds
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Balance should increase by the amount added
    /// </summary>
    [Fact]
    public void AddFunds_ValidAmount_IncreasesBalance()
    {
        // ARRANGE
        var user = User.Create(
            "testuser",
            "test@example.com",
            "Test User",
            "hashedpassword",
            "Buyer");

        var initialBalance = user.Balance;
        var amountToAdd = 100m;

        // ACT
        user.AddFunds(amountToAdd);

        // ASSERT
        user.Balance.Should().Be(initialBalance + amountToAdd);
    }

    /// <summary>
    /// Test: Deducting funds should decrease balance
    /// =============================================
    /// 
    /// TEST SCENARIO:
    /// - User has sufficient balance
    /// - Deduct funds
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Balance should decrease by the amount deducted
    /// </summary>
    [Fact]
    public void DeductFunds_SufficientBalance_DecreasesBalance()
    {
        // ARRANGE
        var user = User.Create(
            "testuser",
            "test@example.com",
            "Test User",
            "hashedpassword",
            "Buyer");

        user.AddFunds(100m); // Give user some balance
        var initialBalance = user.Balance;
        var amountToDeduct = 50m;

        // ACT
        user.DeductFunds(amountToDeduct);

        // ASSERT
        user.Balance.Should().Be(initialBalance - amountToDeduct);
    }

    /// <summary>
    /// Test: Deducting more than balance should throw exception
    /// =========================================================
    /// 
    /// TEST SCENARIO:
    /// - User has insufficient balance
    /// - Try to deduct more than available
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should throw InvalidOperationException
    /// - Balance should not change
    /// 
    /// WHY TEST THIS?
    /// - Business rule: Balance cannot go negative
    /// - Prevents invalid state
    /// </summary>
    [Fact]
    public void DeductFunds_InsufficientBalance_ThrowsException()
    {
        // ARRANGE
        var user = User.Create(
            "testuser",
            "test@example.com",
            "Test User",
            "hashedpassword",
            "Buyer");

        user.AddFunds(50m); // User has 50
        var initialBalance = user.Balance;
        var amountToDeduct = 100m; // Try to deduct 100 (more than available)

        // ACT & ASSERT
        Action act = () => user.DeductFunds(amountToDeduct);

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*Insufficient*");

        // VERIFY: Balance should not change
        user.Balance.Should().Be(initialBalance);
    }

    /// <summary>
    /// Test: Adding seller rating should calculate average correctly
    /// ============================================================
    /// 
    /// TEST SCENARIO:
    /// - User has existing ratings
    /// - Add new rating
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Average rating should be calculated correctly
    /// - Rating count should increase
    /// </summary>
    [Fact]
    public void AddRating_ValidRating_UpdatesAverage()
    {
        // ARRANGE
        var user = User.Create(
            "testuser",
            "test@example.com",
            "Test User",
            "hashedpassword",
            "Seller");

        // ACT: Add ratings
        user.AddRating(4.0m);
        user.AddRating(5.0m);
        user.AddRating(3.0m);

        // ASSERT
        // Average should be (4 + 5 + 3) / 3 = 4.0
        user.SellerRating.Should().BeApproximately(4.0m, 0.01m);
        user.RatingCount.Should().Be(3);
    }
}

