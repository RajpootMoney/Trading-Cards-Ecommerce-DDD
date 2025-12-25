using System.Collections.Concurrent;
using System.Threading;

namespace TradingCardCommerce.Presentation.Middleware;

/// <summary>
/// Request Throttling Middleware
/// =============================
/// Limits the number of concurrent requests per client (IP address).
/// 
/// Difference from Rate Limiting:
/// - Rate Limiting: Limits requests per time period (e.g., 100 requests/minute)
/// - Request Throttling: Limits concurrent requests (e.g., max 5 simultaneous requests)
/// 
/// Use Cases:
/// - Prevent resource exhaustion from too many concurrent connections
/// - Control server load during high traffic
/// - Protect against connection flooding attacks
/// 
/// How It Works:
/// - Tracks concurrent requests per IP address
/// - Uses SemaphoreSlim to limit concurrent requests
/// - Returns 429 (Too Many Requests) when limit exceeded
/// </summary>
public class RequestThrottlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestThrottlingMiddleware> _logger;
    private readonly RequestThrottlingOptions _options;
    
    // Dictionary to track semaphores per IP address
    private readonly ConcurrentDictionary<string, SemaphoreSlim> _semaphores = new();

    public RequestThrottlingMiddleware(
        RequestDelegate next, 
        ILogger<RequestThrottlingMiddleware> logger,
        RequestThrottlingOptions options)
    {
        _next = next;
        _logger = logger;
        _options = options;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var clientIp = GetClientIpAddress(context);
        
        if (string.IsNullOrEmpty(clientIp))
        {
            await _next(context);
            return;
        }

        // Get or create semaphore for this IP
        var semaphore = _semaphores.GetOrAdd(clientIp, _ => 
            new SemaphoreSlim(_options.MaxConcurrentRequests, _options.MaxConcurrentRequests));

        // Try to acquire semaphore (non-blocking)
        if (!await semaphore.WaitAsync(TimeSpan.Zero))
        {
            _logger.LogWarning(
                "Request throttled for IP {ClientIp} - max concurrent requests ({MaxConcurrent}) exceeded",
                clientIp, _options.MaxConcurrentRequests);
            
            context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
            context.Response.Headers.Append("Retry-After", _options.RetryAfterSeconds.ToString());
            await context.Response.WriteAsync("Too many concurrent requests. Please try again later.");
            return;
        }

        try
        {
            await _next(context);
        }
        finally
        {
            // Release semaphore when request completes
            semaphore.Release();
            
            // Clean up unused semaphores periodically (optional optimization)
            CleanupUnusedSemaphores();
        }
    }

    private string GetClientIpAddress(HttpContext context)
    {
        // RUNTIME ERROR PREVENTION: Validate context is not null
        // ======================================================
        if (context?.Request == null)
        {
            return string.Empty;
        }

        // Check for forwarded IP (from proxy/load balancer)
        // RUNTIME ERROR PREVENTION: Safe access to headers
        // =================================================
        var forwardedFor = context.Request.Headers?["X-Forwarded-For"].FirstOrDefault();
        if (!string.IsNullOrEmpty(forwardedFor))
        {
            // RUNTIME ERROR PREVENTION: Safe Split operation
            // ===============================================
            var parts = forwardedFor.Split(',');
            if (parts.Length > 0)
            {
                var ip = parts[0].Trim();
                if (System.Net.IPAddress.TryParse(ip, out _))
                {
                    return ip;
                }
            }
        }

        // Check X-Real-IP header
        var realIp = context.Request.Headers?["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp) && System.Net.IPAddress.TryParse(realIp, out _))
        {
            return realIp;
        }

        // Fall back to connection remote IP
        return context.Connection?.RemoteIpAddress?.ToString() ?? string.Empty;
    }

    private void CleanupUnusedSemaphores()
    {
        // Periodically clean up semaphores with no waiters
        // This is a simple implementation - in production, use a more sophisticated cleanup strategy
        // RUNTIME ERROR PREVENTION: Check _semaphores is not null before accessing
        // =========================================================================
        if (_semaphores == null || _semaphores.Count <= 1000)
        {
            return; // Only cleanup if we have many entries
        }

        try
        {
            var keysToRemove = _semaphores
                .Where(kvp => kvp.Value != null && kvp.Value.CurrentCount == _options.MaxConcurrentRequests)
                .Select(kvp => kvp.Key)
                .ToList();

            foreach (var key in keysToRemove)
            {
                if (_semaphores.TryRemove(key, out var semaphore))
                {
                    // RUNTIME ERROR PREVENTION: Check semaphore is not null before disposing
                    if (semaphore != null)
                    {
                        semaphore.Dispose();
                    }
                }
            }
        }
        catch (Exception ex)
        {
            // RUNTIME ERROR PREVENTION: Don't let cleanup errors crash the application
            // ========================================================================
            _logger.LogWarning(ex, "Error during semaphore cleanup - continuing normally");
        }
    }
}

/// <summary>
/// Configuration options for request throttling
/// </summary>
public class RequestThrottlingOptions
{
    /// <summary>
    /// Maximum concurrent requests allowed per IP address
    /// </summary>
    public int MaxConcurrentRequests { get; set; } = 10;
    
    /// <summary>
    /// Retry-After header value in seconds
    /// </summary>
    public int RetryAfterSeconds { get; set; } = 60;
}

