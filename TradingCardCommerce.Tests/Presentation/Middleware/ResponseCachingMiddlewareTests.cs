using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using System.Net;
using TradingCardCommerce.Presentation.Middleware;
using Xunit;

namespace TradingCardCommerce.Tests.Presentation.Middleware;

/// <summary>
/// Unit Tests for ResponseCachingMiddleware
/// ========================================
/// 
/// HTTP CACHING TESTING:
/// =====================
/// 
/// This middleware adds HTTP cache headers to responses:
/// - Cache-Control: max-age=300
/// - ETag: "abc123"
/// - Last-Modified: timestamp
/// - Vary: Accept-Encoding
/// 
/// WHAT TO TEST:
/// ============
/// 1. Cache headers are added to GET requests
/// 2. 304 Not Modified is returned when ETag matches
/// 3. Headers are NOT added to POST/PUT/DELETE requests
/// 4. Headers are NOT added to authenticated requests
/// </summary>
public class ResponseCachingMiddlewareTests
{
    private readonly Mock<ILogger<ResponseCachingMiddleware>> _loggerMock;
    private readonly ResponseCachingMiddleware _middleware;

    public ResponseCachingMiddlewareTests()
    {
        _loggerMock = new Mock<ILogger<ResponseCachingMiddleware>>();
        
        // MOCK NEXT MIDDLEWARE: Simple delegate that completes
        RequestDelegate next = (context) => Task.CompletedTask;
        
        _middleware = new ResponseCachingMiddleware(next, _loggerMock.Object);
    }

    /// <summary>
    /// Test: GET request should have cache headers added
    /// ==================================================
    /// 
    /// VERIFIES:
    /// - Cache-Control header is added
    /// - ETag header is added
    /// - Last-Modified header is added
    /// - Vary header is added
    /// </summary>
    [Fact]
    public async Task InvokeAsync_GetRequest_AddsCacheHeaders()
    {
        // ARRANGE: Create HTTP context for GET request
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/users";
        context.User = new System.Security.Claims.ClaimsPrincipal(); // Not authenticated

        // ACT: Invoke middleware
        await _middleware.InvokeAsync(context);

        // ASSERT: Cache headers should be present
        context.Response.Headers.Should().ContainKey("Cache-Control");
        context.Response.Headers.Should().ContainKey("ETag");
        context.Response.Headers.Should().ContainKey("Last-Modified");
        context.Response.Headers.Should().ContainKey("Vary");

        // ASSERT: Cache-Control should have correct value
        context.Response.Headers["Cache-Control"].ToString().Should().Contain("public");
        context.Response.Headers["Cache-Control"].ToString().Should().Contain("max-age=300");

        // ASSERT: Vary should be Accept-Encoding
        context.Response.Headers["Vary"].ToString().Should().Be("Accept-Encoding");
    }

    /// <summary>
    /// Test: POST request should NOT have cache headers
    /// =================================================
    /// 
    /// VERIFIES:
    /// - Cache headers are NOT added to non-GET requests
    /// - Only GET requests should be cached
    /// </summary>
    [Fact]
    public async Task InvokeAsync_PostRequest_DoesNotAddCacheHeaders()
    {
        // ARRANGE: Create HTTP context for POST request
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/users";

        // ACT: Invoke middleware
        await _middleware.InvokeAsync(context);

        // ASSERT: Cache headers should NOT be present
        context.Response.Headers.Should().NotContainKey("Cache-Control");
        context.Response.Headers.Should().NotContainKey("ETag");
    }

    /// <summary>
    /// Test: Authenticated request should NOT have cache headers
    /// ==========================================================
    /// 
    /// VERIFIES:
    /// - Cache headers are NOT added to authenticated requests
    /// - User-specific data should not be cached
    /// </summary>
    [Fact]
    public async Task InvokeAsync_AuthenticatedRequest_DoesNotAddCacheHeaders()
    {
        // ARRANGE: Create authenticated HTTP context
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/users";
        
        // Create authenticated user
        var identity = new System.Security.Claims.ClaimsIdentity("Bearer");
        identity.AddClaim(new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.Name, "testuser"));
        context.User = new System.Security.Claims.ClaimsPrincipal(identity);

        // ACT: Invoke middleware
        await _middleware.InvokeAsync(context);

        // ASSERT: Cache headers should NOT be present
        context.Response.Headers.Should().NotContainKey("Cache-Control");
        context.Response.Headers.Should().NotContainKey("ETag");
    }

    /// <summary>
    /// Test: Request with matching ETag should return 304 Not Modified
    /// ================================================================
    /// 
    /// CACHE VALIDATION:
    /// =================
    /// When client sends If-None-Match header matching ETag:
    /// - Server should return 304 Not Modified
    /// - No response body needed (saves bandwidth)
    /// </summary>
    [Fact]
    public async Task InvokeAsync_MatchingETag_Returns304NotModified()
    {
        // ARRANGE: Create HTTP context with If-None-Match header
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/users";
        context.User = new System.Security.Claims.ClaimsPrincipal(); // Not authenticated

        // First call to generate ETag
        await _middleware.InvokeAsync(context);
        var etag = context.Response.Headers["ETag"].ToString();

        // Create new context with If-None-Match header
        var newContext = new DefaultHttpContext();
        newContext.Request.Method = "GET";
        newContext.Request.Path = "/api/users";
        newContext.Request.Headers["If-None-Match"] = etag;
        newContext.User = new System.Security.Claims.ClaimsPrincipal();

        // ACT: Invoke middleware with matching ETag
        await _middleware.InvokeAsync(newContext);

        // ASSERT: Should return 304 Not Modified
        newContext.Response.StatusCode.Should().Be((int)HttpStatusCode.NotModified);
        newContext.Response.Headers["ETag"].ToString().Should().Be(etag);
    }

    /// <summary>
    /// Test: Request with non-matching ETag should return full response
    /// ================================================================
    /// 
    /// VERIFIES:
    /// - When ETag doesn't match, full response is returned
    /// - Status code should be 200 OK (or whatever the endpoint returns)
    /// </summary>
    [Fact]
    public async Task InvokeAsync_NonMatchingETag_ReturnsFullResponse()
    {
        // ARRANGE: Create HTTP context with non-matching If-None-Match header
        var context = new DefaultHttpContext();
        context.Request.Method = "GET";
        context.Request.Path = "/api/users";
        context.Request.Headers["If-None-Match"] = "\"different-etag\"";
        context.User = new System.Security.Claims.ClaimsPrincipal();

        // ACT: Invoke middleware
        await _middleware.InvokeAsync(context);

        // ASSERT: Should NOT return 304 (should continue to next middleware)
        context.Response.StatusCode.Should().NotBe((int)HttpStatusCode.NotModified);
        
        // ASSERT: Cache headers should be present
        context.Response.Headers.Should().ContainKey("Cache-Control");
        context.Response.Headers.Should().ContainKey("ETag");
    }
}

