# Unit Testing Guide

This document explains the unit testing approach used in this project and provides guidance on testing best practices.

## 📚 Table of Contents

1. [What is Unit Testing?](#what-is-unit-testing)
2. [Testing Framework](#testing-framework)
3. [Test Organization](#test-organization)
4. [Testing Patterns](#testing-patterns)
5. [Best Practices](#best-practices)
6. [Running Tests](#running-tests)

---

## What is Unit Testing?

### Definition
**Unit Testing** is a software testing method where individual units of code (methods, classes, functions) are tested in isolation to verify they work correctly.

### Key Characteristics
- **Fast**: Tests run in milliseconds
- **Isolated**: Tests don't depend on external systems (database, APIs, file system)
- **Repeatable**: Same test always produces same result
- **Independent**: Tests can run in any order
- **Self-Validating**: Test clearly passes or fails

### Why Unit Testing?

1. **Early Bug Detection**: Catch bugs before they reach production
2. **Documentation**: Tests serve as executable documentation
3. **Refactoring Confidence**: Safe to refactor when tests pass
4. **Design Feedback**: Writing tests reveals design issues
5. **Regression Prevention**: Prevents bugs from coming back

---

## Testing Framework

### xUnit
This project uses **xUnit** as the testing framework.

**Why xUnit?**
- Modern, clean API
- Built-in support for async/await
- Theory/InlineData for parameterized tests
- Excellent .NET integration

### Key Attributes

- `[Fact]` - Marks a test method
- `[Theory]` - Marks a parameterized test
- `[InlineData]` - Provides test data for theories

### Example:
```csharp
[Fact]
public void Test_Something_ShouldWork()
{
    // Test code
}

[Theory]
[InlineData(1, 2, 3)]
[InlineData(5, 5, 10)]
public void Add_TwoNumbers_ReturnsSum(int a, int b, int expected)
{
    var result = a + b;
    Assert.Equal(expected, result);
}
```

---

## Test Organization

### Project Structure
```
TradingCardCommerce.Tests/
├── Application/
│   └── Commands/
│       ├── CreateUserCommandHandlerTests.cs
│       └── LoginCommandHandlerTests.cs
├── Domain/
│   ├── Entities/
│   │   └── UserTests.cs
│   └── ValueObjects/
│       └── MoneyTests.cs
└── Presentation/
    └── Middleware/
        └── SecurityHeadersMiddlewareTests.cs
```

### Naming Conventions

**Test Class Names:**
- Format: `{ClassName}Tests`
- Example: `CreateUserCommandHandlerTests`

**Test Method Names:**
- Format: `{MethodName}_{Scenario}_{ExpectedBehavior}`
- Example: `Handle_ValidUser_ReturnsUserDto`

**Why This Naming?**
- Clear and descriptive
- Easy to understand what's being tested
- Self-documenting

---

## Testing Patterns

### 1. AAA Pattern (Arrange-Act-Assert)

The most common testing pattern:

```csharp
[Fact]
public void Test_Example_ShouldWork()
{
    // ARRANGE: Set up test data and dependencies
    var input = "test";
    var expected = "TEST";
    
    // ACT: Execute the code being tested
    var result = input.ToUpper();
    
    // ASSERT: Verify the expected outcome
    Assert.Equal(expected, result);
}
```

### 2. Mocking Dependencies

Use **Moq** to create fake implementations:

```csharp
// Create mock
var repositoryMock = new Mock<IUserRepository>();

// Setup behavior
repositoryMock
    .Setup(r => r.GetByIdAsync(It.IsAny<Guid>()))
    .ReturnsAsync(user);

// Verify calls
repositoryMock.Verify(
    r => r.GetByIdAsync(It.IsAny<Guid>()),
    Times.Once);
```

### 3. Fluent Assertions

Use **FluentAssertions** for readable assertions:

```csharp
// Traditional Assert
Assert.Equal(expected, result);
Assert.True(result.IsValid);

// Fluent Assertions (more readable)
result.Should().Be(expected);
result.Should().NotBeNull();
result.IsValid.Should().BeTrue();
```

---

## Best Practices

### 1. Test One Thing
Each test should verify one specific behavior:

```csharp
// ❌ BAD: Tests multiple things
[Fact]
public void Test_User_CreatesAndUpdates()
{
    // Creates user
    // Updates user
    // Deletes user
}

// ✅ GOOD: Tests one thing
[Fact]
public void Create_ValidData_ReturnsUser()
{
    // Only tests creation
}
```

### 2. Use Descriptive Names
Test names should clearly describe what's being tested:

```csharp
// ❌ BAD
[Fact]
public void Test1() { }

// ✅ GOOD
[Fact]
public void Handle_ValidUser_ReturnsUserDto() { }
```

### 3. Test Edge Cases
Don't just test the happy path:

```csharp
// Happy path
[Fact]
public void AddFunds_ValidAmount_IncreasesBalance() { }

// Edge cases
[Fact]
public void AddFunds_NegativeAmount_ThrowsException() { }
[Fact]
public void AddFunds_ZeroAmount_DoesNotChangeBalance() { }
```

### 4. Keep Tests Independent
Tests should not depend on each other:

```csharp
// ❌ BAD: Tests depend on execution order
private static int counter = 0;

[Fact]
public void Test1() { counter++; }

[Fact]
public void Test2() { Assert.Equal(1, counter); }

// ✅ GOOD: Each test is independent
[Fact]
public void Test1() 
{ 
    var counter = 0;
    counter++;
    Assert.Equal(1, counter);
}
```

### 5. Use Test Data Builders
Create helper methods for test data:

```csharp
private User CreateTestUser()
{
    return User.Create(
        "testuser",
        "test@example.com",
        "Test User",
        "hashedpassword",
        "Buyer");
}
```

### 6. Test Behavior, Not Implementation
Focus on what the code does, not how:

```csharp
// ❌ BAD: Tests implementation details
[Fact]
public void Test_Repository_CallsAddAsync()
{
    // Too focused on HOW it works
}

// ✅ GOOD: Tests behavior
[Fact]
public void Handle_ValidUser_CreatesUser()
{
    // Focuses on WHAT it does
}
```

---

## Running Tests

### Command Line
```bash
# Run all tests
dotnet test

# Run with verbose output
dotnet test --verbosity normal

# Run specific test project
dotnet test TradingCardCommerce.Tests

# Run with code coverage
dotnet test --collect:"XPlat Code Coverage"
```

### Visual Studio
- Right-click on test project → Run Tests
- Use Test Explorer window
- Debug tests with breakpoints

### Test Output
Tests provide clear feedback:
- ✅ Green checkmark = Test passed
- ❌ Red X = Test failed
- ⚠️ Yellow warning = Test skipped

---

## Test Coverage

### What to Test

**High Priority:**
- Business logic
- Domain entities
- Command/Query handlers
- Critical paths

**Medium Priority:**
- Services
- Middleware
- Validators

**Low Priority:**
- Simple getters/setters
- DTOs (unless they have logic)
- Infrastructure (often integration tested)

### Coverage Goals
- **Aim for 70-80% coverage** of business logic
- **100% coverage is not always necessary**
- Focus on **critical paths** and **business rules**

---

## Common Testing Scenarios

### Testing Commands
```csharp
[Fact]
public async Task Handle_ValidCommand_ReturnsResult()
{
    // Arrange: Set up mocks and test data
    // Act: Execute command handler
    // Assert: Verify result and interactions
}
```

### Testing Queries
```csharp
[Fact]
public async Task Handle_ValidQuery_ReturnsData()
{
    // Arrange: Set up repository mocks
    // Act: Execute query handler
    // Assert: Verify returned data
}
```

### Testing Domain Entities
```csharp
[Fact]
public void Method_ValidInput_ChangesState()
{
    // Arrange: Create entity
    // Act: Call method
    // Assert: Verify state changed correctly
}
```

### Testing Middleware
```csharp
[Fact]
public async Task InvokeAsync_Request_AddsHeaders()
{
    // Arrange: Create HttpContext
    // Act: Invoke middleware
    // Assert: Verify headers added
}
```

---

## Troubleshooting

### Test Not Running
- Check test method has `[Fact]` or `[Theory]` attribute
- Ensure test project references are correct
- Rebuild solution

### Mock Not Working
- Verify mock is set up before use
- Check `It.IsAny<T>()` matches parameter type
- Ensure `ReturnsAsync()` for async methods

### Assertion Failures
- Use FluentAssertions for better error messages
- Check expected vs actual values
- Verify test data is correct

---

## Additional Resources

- [xUnit Documentation](https://xunit.net/)
- [Moq Documentation](https://github.com/moq/moq4)
- [FluentAssertions Documentation](https://fluentassertions.com/)
- [Unit Testing Best Practices](https://learn.microsoft.com/en-us/dotnet/core/testing/unit-testing-best-practices)

---

## Summary

Unit testing is essential for:
- ✅ Catching bugs early
- ✅ Documenting code behavior
- ✅ Enabling safe refactoring
- ✅ Building confidence in code quality

Remember:
- **Test behavior, not implementation**
- **Keep tests simple and focused**
- **Use descriptive names**
- **Test edge cases**
- **Keep tests independent**

Happy Testing! 🧪

