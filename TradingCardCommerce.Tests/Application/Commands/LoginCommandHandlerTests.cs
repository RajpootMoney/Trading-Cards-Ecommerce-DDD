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
/// Unit Tests for LoginCommandHandler
/// ===================================
/// 
/// TESTING AUTHENTICATION LOGIC:
/// =============================
/// 
/// This handler tests critical authentication functionality:
/// - Password verification
/// - JWT token generation
/// - User lookup
/// - Error handling for invalid credentials
/// 
/// SECURITY TESTING CONSIDERATIONS:
/// ================================
/// - Don't reveal if user exists (security best practice)
/// - Verify password hashing is used
/// - Ensure tokens are generated correctly
/// - Test timeout/expiration scenarios
/// </summary>
public class LoginCommandHandlerTests
{
    private readonly Mock<IUserRepository> _userRepositoryMock;
    private readonly Mock<IJwtTokenService> _jwtTokenServiceMock;
    private readonly Mock<ILogger<LoginCommandHandler>> _loggerMock;
    private readonly LoginCommandHandler _handler;

    public LoginCommandHandlerTests()
    {
        _userRepositoryMock = new Mock<IUserRepository>();
        _jwtTokenServiceMock = new Mock<IJwtTokenService>();
        _loggerMock = new Mock<ILogger<LoginCommandHandler>>();
        _handler = new LoginCommandHandler(
            _userRepositoryMock.Object,
            _jwtTokenServiceMock.Object,
            _loggerMock.Object);
    }

    /// <summary>
    /// Test: Login with valid credentials should return token
    /// =======================================================
    /// 
    /// TEST SCENARIO:
    /// - User exists
    /// - Password is correct
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should return LoginResponseDto with token
    /// - JWT service should be called to generate token
    /// </summary>
    [Fact]
    public async Task Handle_ValidCredentials_ReturnsToken()
    {
        // ARRANGE
        var username = "testuser";
        var password = "Password123!";
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);
        
        var user = User.Create(
            username,
            "test@example.com",
            "Test User",
            hashedPassword,
            "Buyer");

        var command = new LoginCommand
        {
            UsernameOrEmail = username,
            Password = password
        };

        var expectedToken = "mock-jwt-token";

        // MOCK SETUP: User exists
        _userRepositoryMock
            .Setup(r => r.GetByUsernameAsync(username, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // MOCK SETUP: JWT service generates token
        _jwtTokenServiceMock
            .Setup(s => s.GenerateToken(user))
            .Returns(expectedToken);

        // ACT
        var result = await _handler.Handle(command, CancellationToken.None);

        // ASSERT
        result.Should().NotBeNull();
        result.Token.Should().Be(expectedToken);
        result.User.Should().NotBeNull();
        result.User.Username.Should().Be(username);

        // VERIFY: JWT service was called
        _jwtTokenServiceMock.Verify(
            s => s.GenerateToken(user),
            Times.Once,
            "JWT service should generate token for valid user");
    }

    /// <summary>
    /// Test: Login with invalid password should throw exception
    /// =======================================================
    /// 
    /// TEST SCENARIO:
    /// - User exists
    /// - Password is incorrect
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should throw BusinessRuleViolationException
    /// - JWT service should NOT be called
    /// 
    /// SECURITY NOTE:
    /// - Don't reveal if user exists (generic error message)
    /// </summary>
    [Fact]
    public async Task Handle_InvalidPassword_ThrowsException()
    {
        // ARRANGE
        var username = "testuser";
        var correctPassword = "Password123!";
        var wrongPassword = "WrongPassword";
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(correctPassword);

        var user = User.Create(
            username,
            "test@example.com",
            "Test User",
            hashedPassword,
            "Buyer");

        var command = new LoginCommand
        {
            UsernameOrEmail = username,
            Password = wrongPassword // Wrong password!
        };

        _userRepositoryMock
            .Setup(r => r.GetByUsernameAsync(username, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user);

        // ACT & ASSERT
        await _handler
            .Invoking(h => h.Handle(command, CancellationToken.None))
            .Should()
            .ThrowAsync<BusinessRuleViolationException>()
            .WithMessage("*Invalid*");

        // VERIFY: JWT service should NOT be called
        _jwtTokenServiceMock.Verify(
            s => s.GenerateToken(It.IsAny<User>()),
            Times.Never,
            "Should not generate token for invalid password");
    }

    /// <summary>
    /// Test: Login with non-existent user should throw exception
    /// =========================================================
    /// 
    /// TEST SCENARIO:
    /// - User doesn't exist
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should throw EntityNotFoundException
    /// - JWT service should NOT be called
    /// </summary>
    [Fact]
    public async Task Handle_UserNotFound_ThrowsException()
    {
        // ARRANGE
        var command = new LoginCommand
        {
            UsernameOrEmail = "nonexistent",
            Password = "Password123!"
        };

        _userRepositoryMock
            .Setup(r => r.GetByUsernameAsync(command.UsernameOrEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync(command.UsernameOrEmail, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null);

        // ACT & ASSERT
        await _handler
            .Invoking(h => h.Handle(command, CancellationToken.None))
            .Should()
            .ThrowAsync<EntityNotFoundException>();

        // VERIFY: JWT service should NOT be called
        _jwtTokenServiceMock.Verify(
            s => s.GenerateToken(It.IsAny<User>()),
            Times.Never,
            "Should not generate token when user doesn't exist");
    }

    /// <summary>
    /// Test: Login with email instead of username should work
    /// =====================================================
    /// 
    /// TEST SCENARIO:
    /// - User provides email instead of username
    /// - Password is correct
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Should find user by email
    /// - Should return token
    /// </summary>
    [Fact]
    public async Task Handle_LoginWithEmail_ReturnsToken()
    {
        // ARRANGE
        var email = "test@example.com";
        var password = "Password123!";
        var hashedPassword = BCrypt.Net.BCrypt.HashPassword(password);

        var user = User.Create(
            "testuser",
            email,
            "Test User",
            hashedPassword,
            "Buyer");

        var command = new LoginCommand
        {
            UsernameOrEmail = email, // Using email instead of username
            Password = password
        };

        _userRepositoryMock
            .Setup(r => r.GetByUsernameAsync(email, It.IsAny<CancellationToken>()))
            .ReturnsAsync((User?)null); // Not found by username

        _userRepositoryMock
            .Setup(r => r.GetByEmailAsync(email, It.IsAny<CancellationToken>()))
            .ReturnsAsync(user); // Found by email

        _jwtTokenServiceMock
            .Setup(s => s.GenerateToken(user))
            .Returns("mock-token");

        // ACT
        var result = await _handler.Handle(command, CancellationToken.None);

        // ASSERT
        result.Should().NotBeNull();
        result.Token.Should().NotBeNullOrEmpty();
        result.User.Email.Should().Be(email);
    }
}

