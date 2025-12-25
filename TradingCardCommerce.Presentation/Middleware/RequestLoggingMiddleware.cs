using System.Diagnostics;

namespace TradingCardCommerce.Presentation.Middleware;

/// <summary>
/// Request/Response logging middleware.
/// This middleware logs all HTTP requests and responses for:
/// 1. Performance monitoring
/// 2. Security auditing
/// 3. Debugging and troubleshooting
/// 4. API usage analytics
/// 
/// Following enterprise best practices, it logs:
/// - Request method, path, and query string
/// - Response status code
/// - Request duration (performance metrics)
/// - Correlation ID for request tracking
/// </summary>
public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // RUNTIME ERROR PREVENTION: Validate context is not null
        // ======================================================
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        var stopwatch = Stopwatch.StartNew();
        var correlationId = context.TraceIdentifier ?? Guid.NewGuid().ToString();

        // Log request
        // RUNTIME ERROR PREVENTION: Safe access to request properties
        // ============================================================
        var method = context.Request?.Method ?? "UNKNOWN";
        var path = context.Request?.Path.ToString() ?? "UNKNOWN";
        var queryString = context.Request?.QueryString.ToString() ?? "";

        _logger.LogInformation(
            "Incoming request: {Method} {Path}{QueryString} | CorrelationId: {CorrelationId}",
            method,
            path,
            queryString,
            correlationId);

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();

            // Log response
            // RUNTIME ERROR PREVENTION: Safe access to response properties
            // ==============================================================
            var statusCode = context.Response?.StatusCode ?? 0;
            _logger.LogInformation(
                "Request completed: {Method} {Path} | Status: {StatusCode} | Duration: {Duration}ms | CorrelationId: {CorrelationId}",
                method,
                path,
                statusCode,
                stopwatch.ElapsedMilliseconds,
                correlationId);

            // Log slow requests as warnings
            if (stopwatch.ElapsedMilliseconds > 1000)
            {
                _logger.LogWarning(
                    "Slow request detected: {Method} {Path} took {Duration}ms | CorrelationId: {CorrelationId}",
                    method,
                    path,
                    stopwatch.ElapsedMilliseconds,
                    correlationId);
            }
        }
    }
}

