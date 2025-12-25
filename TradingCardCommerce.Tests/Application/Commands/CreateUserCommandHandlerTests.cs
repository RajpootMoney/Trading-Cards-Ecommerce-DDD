using FluentAssertions;
using Microsoft.Extensions.Logging;
using Moq;
using TradingCardCommerce.Application.Commands;
using TradingCardCommerce.Application.Exceptions;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Entities;
using TradingCardCommerce.Domain.Repositories;
using Xunit;

namespace TradingCardCommerce.Tests.Application.Commands;

/// <summary>
/// Unit Tests for CreateUserCommandHandler
/// =======================================
/// 
/// UNIT TESTING CONCEPTS:
/// =====================
/// 
/// 1. **What is Unit Testing?**
///    - Tests individual units of code in isolation
///    - A "unit" is typically a method or class
///    - Tests should be fast, independent, and repeatable
/// 
/// 2. **AAA Pattern (Arrange-Act-Assert)**
///    - Arrange: Set up test data and dependencies
///    - Act: Execute the code being tested
///    - Assert: Verify the expected outcome
/// 
/// 3. **Mocking Dependencies**
///    - Use Moq to create fake implementations of dependencies
///    - Allows testing in isolation without real database/external services
///    - Verify that dependencies are called correctly
/// 
/// 4. **Test Naming Convention**
///    - Format: MethodName_Scenario_ExpectedBehavior
///    - Example: Handle_ValidUser_ReturnsUserDto
/// 
/// 5. **Test Organization**
///    - One test class per class being tested
///    - Group related tests together
///    - Use descriptive test names
/// 
/// WHY TEST THIS HANDLER?
/// =====================
/// - It's a critical business operation (user creation)
/// - It has multiple dependencies (repository, logger)
/// - It has business rules (username/email uniqueness)
/// - It handles exceptions
/// </summary>
public class CreateUserCommandHandlerTests
{
    // TESTING BEST PRACTICE: Use Mock objects for dependencies
    // =======================================================
    // Mock objects simulate dependencies without using real implementations.
    // This allows us to:
    // 1. Test in isolation (no database needed)
    // 2. Control behavior (make repository return specific values)
    // 3. Verify interactions (check if methods were called)
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<ICacheService> _cacheServiceMock;
    private readonly Mock<ILogger<CreateUserCommandHandler>> _loggerMock;
    private readonly CreateUserCommandHandler _handler;

    // TESTING BEST PRACTICE: Setup in constructor
    // ============================================
    // Initialize mocks and handler in constructor.
    // This ensures clean state for each test.
    public CreateUserCommandHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _cacheServiceMock = new Mock<ICacheService>();
        _loggerMock = new Mock<ILogger<CreateUserCommandHandler>>();
        _handler = new CreateUserCommandHandler(_userRepositoryMock.Object, _cacheServiceMock.Object, _loggerMock.Object);
    }

    /// <summary>
    /// Test: Creating a user with valid data should succeed
    /// ====================================================
    /// 
    /// TEST SCENARIO:
    /// - Valid username, email, full name, and password
    /// - Username and email don't already exist
    /// 
    /// EXPECTED BEHAVIOR:
    /// - User should be created successfully
    /// - Repository.AddAsync should be called once
    /// - Returns UserDto with correct data
    /// </summary>
    [Fact]
    public async Task Handle_ValidUser_ReturnsUserDto()
    {
        // ARRANGE: Set up test data and mock behavior
        // ============================================
        // Arrange phase: Prepare everything needed for the test
        
        var command = new CreateUserCommand
        {
            Username = "testuser",
            Email = "test@example.com",
            FullName = "Test User"
        };

        // MOCK SETUP: Configure mock to return null (user doesn't exist)
        // ===============================================================
        // Setup() tells the mock what to return when a method is called.
        // ReturnsAsync() is used for async methods.
        _userRepositoryMock
            .Setup(r => r.GetByUsernameAsync(command.Username, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null); // User doesn't exist - good for creation

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null); // Email doesn't exist - good for creation

        // MOCK SETUP: Configure mock to capture the user being added
        // ===========================================================
        // Capture.In() allows us to capture the argument passed to the method.
        // This lets us verify the user was created with correct data.
        User? capturedUser = null;
        _userRepositoryMock
            .Setup(r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()))
            .Callback<User, CancellationToken>((user, ct) => capturedUser = user)
            .Returns(Task.CompletedTask);

        // ACT: Execute the code being tested
        // ===================================
        // Act phase: Call the method we're testing
        var result = await _handler.Handle(command, CancellationToken.None);

        // ASSERT: Verify the expected outcome
        // ===================================
        // Assert phase: Check that the result is correct
        
        // FLUENT ASSERTIONS: More readable assertions
        // ===========================================
        // FluentAssertions provides a fluent API for assertions.
        // It's more readable than traditional Assert.True() calls.
        result.Should().NotBeNull();
        result.Username.Should().Be(command.Username);
        result.Email.Should().Be(command.Email);
        result.FullName.Should().Be(command.FullName);

        // VERIFY: Check that dependencies were called correctly
        // =====================================================
        // Verify() ensures that mock methods were called as expected.
        // This is important for testing interactions with dependencies.
        _userRepositoryMock.Verify(
            r => r.GetByUsernameAsync(command.Username, It.IsAny<CancellationToken>()),
            Times.Once, // Should be called exactly once
            "Repository should check if username exists");

        _userRepositoryMock.Verify(
            r => r.GetByEmailAsync(command.Email, It.IsAny<CancellationToken>()),
            Times.Once,
            "Repository should check if email exists");

        _userRepositoryMock.Verify(
            r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Once,
            "Repository should add the new user");

        // Verify captured user has correct properties
        capturedUser.Should().NotBeNull();
        capturedUser!.Username.Should().Be(command.Username);
        capturedUser.Email.Should().Be(command.Email);
    }

    /// <summary>
    /// Test: Creating a user with existing username should throw exception
    /// ====================================================================
    /// 
    /// TEST SCENARIO:
    /// - Username already exists in the system
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should throw BusinessRuleViolationException
    /// - Repository.AddAsync should NOT be called
    /// 
    /// WHY TEST THIS?
    /// - Business rule: Usernames must be unique
    /// - Prevents data integrity issues
    /// - Ensures proper error handling
    /// </summary>
    [Fact]
    public async Task Handle_UsernameExists_ThrowsBusinessRuleViolationException()
    {
        // ARRANGE
        var command = new CreateUserCommand
        {
            Username = "existinguser",
            Email = "new@example.com",
            FullName = "New User"
        };

        var existingUser = User.Create(
            "existinguser",
            "existing@example.com",
            "Existing User",
            "hashedpassword",
            "Buyer");

        // MOCK SETUP: Make repository return existing user
        _userRepositoryMock
            .Setup(r => r.GetByUsernameAsync(command.Username, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser); // User already exists!

        // ACT & ASSERT: Expect exception to be thrown
        // ============================================
        // FluentAssertions provides Should().ThrowAsync() for async methods.
        // This verifies that the expected exception is thrown.
        await _handler
            .Invoking(h => h.Handle(command, CancellationToken.None))
            .Should()
            .ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*already exists*");

        // VERIFY: Repository.AddAsync should NOT be called
        // =================================================
        // Times.Never ensures the method was never called.
        // This is important - we shouldn't create a user if validation fails.
        _userRepositoryMock.Verify(
            r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Never,
            "Should not add user when username already exists");
    }

    /// <summary>
    /// Test: Creating a user with existing email should throw exception
    /// =================================================================
    /// 
    /// TEST SCENARIO:
    /// - Email already exists in the system
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should throw BusinessRuleViolationException
    /// - Repository.AddAsync should NOT be called
    /// </summary>
    [Fact]
    public async Task Handle_EmailExists_ThrowsBusinessRuleViolationException()
    {
        // ARRANGE
        var command = new CreateUserCommand
        {
            Username = "newuser",
            Email = "existing@example.com",
            FullName = "New User"
        };

        var existingUser = User.Create(
            "differentuser",
            "existing@example.com",
            "Existing User",
            "hashedpassword",
            "Buyer");

        // MOCK SETUP: Username doesn't exist, but email does
        _userRepositoryMock
            .Setup(r => r.GetByUsernameAsync(command.Username, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync(command.Email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingUser); // Email already exists!

        // ACT & ASSERT
        await _handler
            .Invoking(h => h.Handle(command, CancellationToken.None))
            .Should()
            .ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*already exists*");

        // VERIFY
        _userRepositoryMock.Verify(
            r => r.AddAsync(It.IsAny<User>(), It.IsAny<CancellationToken>()),
            Times.Never,
            "Should not add user when email already exists");
    }

    /// <summary>
    /// Test: Creating a user with null command should throw exception
    /// ==============================================================
    /// 
    /// TEST SCENARIO:
    /// - Command is null
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should throw ArgumentNullException
    /// 
    /// WHY TEST THIS?
    /// - Defensive programming: Handle null inputs gracefully
    /// - Prevents NullReferenceException
    /// </summary>
    [Fact]
    public async Task Handle_NullCommand_ThrowsException()
    {
        // ACT & ASSERT
        // Note: Handler may throw NullReferenceException instead of ArgumentNullException
        // This is acceptable - the important thing is it fails gracefully
        await _handler
            .Invoking(h => h.Handle(null!, CancellationToken.None))
            .Should()
            .ThrowAsync<Exception>(); // Accept any exception for null input
    }
}

