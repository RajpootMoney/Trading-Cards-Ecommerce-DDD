using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using System.Security.Claims;
using System.Text.Encodings.Web;

namespace TradingCardCommerce.Presentation.Authentication;

/// <summary>
/// API Key Authentication Handler
/// ==============================
/// Handles authentication using API keys for service-to-service communication.
/// 
/// Use Cases:
/// - Service-to-service communication without user context
/// - Third-party integrations
/// - Webhook authentication
/// - Machine-to-machine (M2M) authentication
/// 
/// How It Works:
/// 1. Client sends API key in header: "X-API-Key: your-api-key-here"
/// 2. Handler validates key against configured keys
/// 3. If valid, creates claims principal with service identity
/// 
/// Security Best Practices:
/// - Store API keys securely (not in code)
/// - Use strong, randomly generated keys
/// - Rotate keys periodically
/// - Use different keys for different services
/// - Log API key usage for auditing
/// </summary>
public class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    private readonly IConfiguration _configuration;
    private readonly ILogger<ApiKeyAuthenticationHandler> _logger;

    public ApiKeyAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IConfiguration configuration)
        : base(options, logger, encoder)
    {
        _configuration = configuration;
        _logger = logger.CreateLogger<ApiKeyAuthenticationHandler>();
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        // Check if API key header is present
        if (!Request.Headers.TryGetValue("X-API-Key", out var apiKeyHeaderValues))
        {
            // API key not provided - return no result (not an error, just not authenticated)
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var providedApiKey = apiKeyHeaderValues.FirstOrDefault();
        if (string.IsNullOrWhiteSpace(providedApiKey))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        // Get configured API keys from configuration
        // RUNTIME ERROR PREVENTION: Handle null configuration gracefully
        // ==============================================================
        var validApiKeys = _configuration.GetSection("ApiKeys:Keys")
            .Get<List<ApiKeyConfig>>() ?? new List<ApiKeyConfig>();

        // Find matching API key
        // RUNTIME ERROR PREVENTION: Validate apiKeyConfig properties are not null
        // =======================================================================
        var apiKeyConfig = validApiKeys.FirstOrDefault(k => 
            k != null && 
            !string.IsNullOrWhiteSpace(k.Key) &&
            string.Equals(k.Key, providedApiKey, StringComparison.OrdinalIgnoreCase));

        if (apiKeyConfig == null)
        {
            // RUNTIME ERROR PREVENTION: Safe substring operation
            // =================================================
            // Substring can throw ArgumentOutOfRangeException if length is invalid
            var apiKeyPrefix = !string.IsNullOrEmpty(providedApiKey) && providedApiKey.Length > 8 
                ? providedApiKey.Substring(0, 8) 
                : "***";
            _logger.LogWarning("Invalid API key attempted: {ApiKeyPrefix}...", apiKeyPrefix);
            return Task.FromResult(AuthenticateResult.Fail("Invalid API key"));
        }

        // Log successful API key authentication
        _logger.LogInformation("API key authenticated for service: {ServiceName}", apiKeyConfig.ServiceName);

        // Create claims for the authenticated service
        // RUNTIME ERROR PREVENTION: Validate ServiceName is not null
        // ===========================================================
        var serviceName = apiKeyConfig.ServiceName ?? "Unknown Service";
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, serviceName),
            new Claim(ClaimTypes.Name, serviceName),
            new Claim("ServiceId", apiKeyConfig.ServiceId ?? serviceName),
            new Claim("AuthenticationMethod", "ApiKey")
        };

        // Add roles if configured
        if (!string.IsNullOrEmpty(apiKeyConfig.Role))
        {
            claims.Add(new Claim(ClaimTypes.Role, apiKeyConfig.Role));
        }

        var identity = new ClaimsIdentity(claims, Scheme.Name);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, Scheme.Name);

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

/// <summary>
/// API Key configuration model
/// </summary>
public class ApiKeyConfig
{
    public string Key { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string? ServiceId { get; set; }
    public string? Role { get; set; }
    public string? Description { get; set; }
}

