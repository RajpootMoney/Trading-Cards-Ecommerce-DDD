namespace TradingCardCommerce.Application.DTOs;

/// <summary>
/// Standard error response DTO for API error responses.
/// Following REST API best practices, all errors are returned in a consistent format.
/// This improves API usability and makes error handling easier for clients.
/// </summary>
public class ErrorResponseDto
{
    /// <summary>
    /// Error type/category (e.g., "ValidationError", "NotFound", "BusinessRuleViolation").
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Human-readable error message.
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Detailed error information (optional).
    /// </summary>
    public string? Details { get; set; }

    /// <summary>
    /// Validation errors (if applicable).
    /// </summary>
    public Dictionary<string, string[]>? Errors { get; set; }

    /// <summary>
    /// Correlation ID for tracking the request across services.
    /// </summary>
    public string? CorrelationId { get; set; }

    /// <summary>
    /// Timestamp when the error occurred.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

