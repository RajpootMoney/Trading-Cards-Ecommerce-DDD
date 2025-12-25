using System.Net;
using System.Text.Json;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Application.Exceptions;

namespace TradingCardCommerce.Presentation.Middleware;

/// <summary>
/// Global exception handling middleware.
/// This middleware catches all unhandled exceptions and returns a standardized error response.
/// Following enterprise best practices, this ensures:
/// 1. No sensitive information is leaked to clients
/// 2. All errors are logged for monitoring and debugging
/// 3. Consistent error response format across the API
/// 4. Proper HTTP status codes are returned
/// </summary>
public class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
    private readonly IWebHostEnvironment _environment;

    public GlobalExceptionHandlerMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlerMiddleware> logger,
        IWebHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // RUNTIME ERROR PREVENTION: Validate context is not null
        // ======================================================
        if (context == null)
        {
            throw new ArgumentNullException(nameof(context));
        }

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            // RUNTIME ERROR PREVENTION: Safe access to context properties
            // ============================================================
            var requestId = context.TraceIdentifier ?? "UNKNOWN";
            var path = context.Request?.Path.ToString() ?? "UNKNOWN";

            _logger.LogError(ex, 
                "An unhandled exception occurred. RequestId: {RequestId}, Path: {Path}", 
                requestId, 
                path);

            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // RUNTIME ERROR PREVENTION: Validate context and exception are not null
        // ====================================================================
        if (context == null)
        {
            _logger.LogError("HandleExceptionAsync called with null context");
            return;
        }
        if (exception == null)
        {
            _logger.LogError("HandleExceptionAsync called with null exception");
            return;
        }

        // RUNTIME ERROR PREVENTION: Safe access to response
        // ===================================================
        if (context.Response == null)
        {
            _logger.LogError("Context.Response is null - cannot send error response");
            return;
        }

        context.Response.ContentType = "application/json";
        var response = context.Response;

        var errorResponse = new ErrorResponseDto
        {
            CorrelationId = context.TraceIdentifier ?? Guid.NewGuid().ToString(),
            Timestamp = DateTime.UtcNow
        };

        switch (exception)
        {
            case EntityNotFoundException ex:
                response.StatusCode = (int)HttpStatusCode.NotFound;
                errorResponse.Type = "NotFound";
                errorResponse.Message = ex.Message;
                break;

            case BusinessRuleViolationException ex:
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                errorResponse.Type = "BusinessRuleViolation";
                errorResponse.Message = ex.Message;
                break;

            case ValidationException ex:
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                errorResponse.Type = "ValidationError";
                errorResponse.Message = ex.Message;
                errorResponse.Errors = ex.Errors;
                break;

            case ArgumentException ex:
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                errorResponse.Type = "InvalidArgument";
                errorResponse.Message = ex.Message;
                break;

            case InvalidOperationException ex:
                response.StatusCode = (int)HttpStatusCode.BadRequest;
                errorResponse.Type = "InvalidOperation";
                errorResponse.Message = ex.Message;
                break;

            default:
                response.StatusCode = (int)HttpStatusCode.InternalServerError;
                errorResponse.Type = "InternalServerError";
                errorResponse.Message = "An unexpected error occurred. Please try again later.";

                // Only include exception details in development
                if (_environment.IsDevelopment())
                {
                    errorResponse.Details = exception.ToString();
                }
                else
                {
                    // In production, log the full exception but don't expose it to the client
                    _logger.LogError(exception, 
                        "Unhandled exception details. RequestId: {RequestId}", 
                        context.TraceIdentifier);
                }
                break;
        }

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = false
        };

        var jsonResponse = JsonSerializer.Serialize(errorResponse, jsonOptions);
        await response.WriteAsync(jsonResponse);
    }
}

