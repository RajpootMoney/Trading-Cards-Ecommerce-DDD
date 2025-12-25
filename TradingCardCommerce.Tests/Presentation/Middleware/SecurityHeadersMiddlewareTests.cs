using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using System.Net;
using TradingCardCommerce.Presentation.Middleware;
using Xunit;

namespace TradingCardCommerce.Tests.Presentation.Middleware;

/// <summary>
/// Unit Tests for SecurityHeadersMiddleware
/// ========================================
/// 
/// MIDDLEWARE TESTING:
/// ===================
/// 
/// Middleware is tested by:
/// - Creating a mock HttpContext
/// - Invoking the middleware
/// - Verifying response headers are set correctly
/// 
/// WHAT TO TEST IN MIDDLEWARE:
/// ===========================
/// 1. Headers are added to response
/// 2. Next middleware is called
/// 3. Headers have correct values
/// 4. Different scenarios (HTTPS vs HTTP)
/// </summary>
public class SecurityHeadersMiddlewareTests
{
    private readonly Mock<ILogger<SecurityHeadersMiddleware>> _loggerMock;
    private readonly SecurityHeadersMiddleware _middleware;

    public SecurityHeadersMiddlewareTests()
    {
        _loggerMock = new Mock<ILogger<SecurityHeadersMiddleware>>();
        
        // MOCK NEXT MIDDLEWARE: Create a simple delegate that does nothing
        // ================================================================
        // RequestDelegate is a function that takes HttpContext and returns Task.
        // We create a simple mock that just completes successfully.
        RequestDelegate next = (context) => Task.CompletedTask;
        
        _middleware = new SecurityHeadersMiddleware(next, _loggerMock.Object);
    }

    /// <summary>
    /// Test: Security headers should be added to response
    /// ==================================================
    /// 
    /// TEST SCENARIO:
    /// - Middleware processes HTTP request
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Security headers should be added to response
    /// - Next middleware should be called
    /// </summary>
    [Fact]
    public async Task InvokeAsync_HttpRequest_AddsSecurityHeaders()
    {
        // ARRANGE: Create mock HTTP context
        // ==================================
        // HttpContext is complex, so we create a DefaultHttpContext.
        // This is a real implementation that can be used in tests.
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http";
        context.Request.Host = new HostString("localhost");

        // ACT: Invoke middleware
        await _middleware.InvokeAsync(context);

        // ASSERT: Verify headers are added
        // =================================
        // Check that security headers are present in the response.
        context.Response.Headers.Should().ContainKey("X-Content-Type-Options");
        context.Response.Headers["X-Content-Type-Options"].Should().Contain("nosniff");

        context.Response.Headers.Should().ContainKey("X-Frame-Options");
        context.Response.Headers["X-Frame-Options"].Should().Contain("DENY");

        context.Response.Headers.Should().ContainKey("X-XSS-Protection");
        context.Response.Headers["X-XSS-Protection"].Should().Contain("1; mode=block");

        context.Response.Headers.Should().ContainKey("Referrer-Policy");
        context.Response.Headers["Referrer-Policy"].Should().Contain("strict-origin-when-cross-origin");

        context.Response.Headers.Should().ContainKey("Content-Security-Policy");
    }

    /// <summary>
    /// Test: HSTS header should be added for HTTPS requests
    /// ====================================================
    /// 
    /// TEST SCENARIO:
    /// - Request is over HTTPS
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Strict-Transport-Security header should be added
    /// </summary>
    [Fact]
    public async Task InvokeAsync_HttpsRequest_AddsHstsHeader()
    {
        // ARRANGE
        var context = new DefaultHttpContext();
        context.Request.Scheme = "https"; // HTTPS request
        context.Request.Host = new HostString("localhost");

        // ACT
        await _middleware.InvokeAsync(context);

        // ASSERT
        context.Response.Headers.Should().ContainKey("Strict-Transport-Security");
        var hstsHeader = context.Response.Headers["Strict-Transport-Security"].ToString();
        hstsHeader.Should().Contain("max-age=31536000");
    }

    /// <summary>
    /// Test: HSTS header should NOT be added for HTTP requests
    /// =======================================================
    /// 
    /// TEST SCENARIO:
    /// - Request is over HTTP (not HTTPS)
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Strict-Transport-Security header should NOT be added
    /// </summary>
    [Fact]
    public async Task InvokeAsync_HttpRequest_DoesNotAddHstsHeader()
    {
        // ARRANGE
        var context = new DefaultHttpContext();
        context.Request.Scheme = "http"; // HTTP request (not HTTPS)
        context.Request.Host = new HostString("localhost");

        // ACT
        await _middleware.InvokeAsync(context);

        // ASSERT
        context.Response.Headers.Should().NotContainKey("Strict-Transport-Security");
    }

    /// <summary>
    /// Test: Next middleware should be called
    /// ======================================
    /// 
    /// TEST SCENARIO:
    /// - Middleware processes request
    /// 
    /// EXPECTED BEHAVIOR:
    /// - Next middleware in pipeline should be invoked
    /// 
    /// HOW TO TEST THIS:
    /// - Create a mock RequestDelegate that sets a flag
    /// - Verify the flag is set after middleware runs
    /// </summary>
    [Fact]
    public async Task InvokeAsync_Always_CallsNextMiddleware()
    {
        // ARRANGE
        var context = new DefaultHttpContext();
        var nextCalled = false;

        // Create middleware with a next delegate that sets a flag
        RequestDelegate next = (ctx) =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new SecurityHeadersMiddleware(next, _loggerMock.Object);

        // ACT
        await middleware.InvokeAsync(context);

        // ASSERT
        nextCalled.Should().BeTrue("Next middleware should be called");
    }
}

