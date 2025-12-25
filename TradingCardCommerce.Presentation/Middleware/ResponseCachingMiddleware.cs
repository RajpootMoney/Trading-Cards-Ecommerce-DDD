using Microsoft.Extensions.Primitives;

namespace TradingCardCommerce.Presentation.Middleware;

/// <summary>
/// Response caching middleware for HTTP cache headers.
/// 
/// CACHING BEST PRACTICES: HTTP Response Caching
/// =============================================
/// This middleware adds HTTP cache headers to responses, enabling:
/// 1. Browser Caching: Browsers can cache responses locally
/// 2. CDN Caching: Content Delivery Networks can cache responses
/// 3. Proxy Caching: Reverse proxies can cache responses
/// 
/// HTTP Cache Headers Explained:
/// =============================
/// - Cache-Control: max-age=300
///   * Tells browser/CDN to cache for 300 seconds (5 minutes)
///   * After expiration, browser will revalidate with server
/// 
/// - ETag: "abc123"
///   * Entity tag - unique identifier for response content
///   * Browser sends If-None-Match header on subsequent requests
///   * Server returns 304 Not Modified if content unchanged
/// 
/// - Last-Modified: Wed, 21 Oct 2015 07:28:00 GMT
///   * When the resource was last modified
///   * Browser sends If-Modified-Since header on subsequent requests
/// 
/// Cache-Control Directives:
/// =========================
/// - public: Response can be cached by any cache (browser, CDN, proxy)
/// - private: Response can only be cached by browser (not CDN/proxy)
/// - no-cache: Must revalidate with server before using cached response
/// - no-store: Don't cache at all (for sensitive data)
/// - max-age=300: Cache for 300 seconds
/// - must-revalidate: Must revalidate if cache expired
/// 
/// When to Use HTTP Caching:
/// =========================
/// ✅ GET requests (idempotent, safe)
/// ✅ Public data (not user-specific)
/// ✅ Static or semi-static content
/// ✅ API responses that don't change frequently
/// 
/// When NOT to Use HTTP Caching:
/// =============================
/// ❌ POST/PUT/DELETE requests (not idempotent)
/// ❌ User-specific data (unless properly keyed)
/// ❌ Real-time data (stock prices, live updates)
/// ❌ Sensitive data (authentication tokens, personal info)
/// </summary>
public class ResponseCachingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ResponseCachingMiddleware> _logger;

    public ResponseCachingMiddleware(
        RequestDelegate next,
        ILogger<ResponseCachingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Only apply caching to GET requests
        if (context.Request.Method != "GET")
        {
            await _next(context);
            return;
        }

        // Don't cache authenticated endpoints (user-specific data)
        if (context.User?.Identity?.IsAuthenticated == true)
        {
            await _next(context);
            return;
        }

        // Generate ETag based on response content
        // In production, use a hash of the response body
        var etag = GenerateETag(context.Request.Path + context.Request.QueryString);

        // Check if client has cached version (If-None-Match header)
        if (context.Request.Headers.TryGetValue("If-None-Match", out var ifNoneMatch) &&
            ifNoneMatch == etag)
        {
            // Client has current version - return 304 Not Modified
            context.Response.StatusCode = StatusCodes.Status304NotModified;
            context.Response.Headers["ETag"] = etag;
            _logger.LogDebug("Returning 304 Not Modified for path: {Path}", context.Request.Path);
            return;
        }

        // Add cache headers to response
        // CACHING BEST PRACTICE: Set Appropriate Cache Headers
        // ====================================================
        // For public GET endpoints, allow caching for 5 minutes
        // Adjust max-age based on data freshness requirements
        context.Response.Headers.CacheControl = "public, max-age=300"; // 5 minutes
        context.Response.Headers["ETag"] = etag;
        context.Response.Headers["Vary"] = "Accept-Encoding"; // Vary by encoding

        // Add Last-Modified header (current time for dynamic content)
        context.Response.Headers["Last-Modified"] = DateTime.UtcNow.ToString("R");

        await _next(context);
    }

    /// <summary>
    /// Generates an ETag for the request.
    /// In production, this should be a hash of the response content.
    /// For simplicity, we use a hash of the request path and query string.
    /// </summary>
    private string GenerateETag(string content)
    {
        // Simple ETag generation (in production, use proper hash)
        var hash = content.GetHashCode().ToString("X");
        return $"\"{hash}\"";
    }
}

