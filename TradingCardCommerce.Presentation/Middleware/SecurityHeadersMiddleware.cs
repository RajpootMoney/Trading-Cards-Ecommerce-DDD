using Microsoft.AspNetCore.Http;

namespace TradingCardCommerce.Presentation.Middleware;

/// <summary>
/// Security Headers Middleware
/// ===========================
/// Adds security headers to all HTTP responses to protect against common attacks.
/// 
/// Headers Added:
/// - X-Content-Type-Options: Prevents MIME type sniffing
/// - X-Frame-Options: Prevents clickjacking attacks
/// - X-XSS-Protection: Enables XSS filter in browsers
/// - Strict-Transport-Security: Forces HTTPS connections
/// - Content-Security-Policy: Restricts resource loading
/// - Referrer-Policy: Controls referrer information
/// 
/// Why This Matters:
/// - Prevents XSS attacks
/// - Prevents clickjacking
/// - Enforces HTTPS
/// - Protects against MIME sniffing
/// </summary>
public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<SecurityHeadersMiddleware> _logger;

    public SecurityHeadersMiddleware(RequestDelegate next, ILogger<SecurityHeadersMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Add security headers to response
        context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
        context.Response.Headers.Append("X-Frame-Options", "DENY");
        context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
        context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
        
        // HSTS (HTTP Strict Transport Security) - only for HTTPS
        if (context.Request.IsHttps)
        {
            context.Response.Headers.Append("Strict-Transport-Security", "max-age=31536000; includeSubDomains");
        }
        
        // Content Security Policy - adjust based on your needs
        context.Response.Headers.Append("Content-Security-Policy", 
            "default-src 'self'; " +
            "script-src 'self' 'unsafe-inline' 'unsafe-eval'; " +
            "style-src 'self' 'unsafe-inline'; " +
            "img-src 'self' data: https:; " +
            "font-src 'self' data:; " +
            "connect-src 'self'; " +
            "frame-ancestors 'none'");

        await _next(context);
    }
}

