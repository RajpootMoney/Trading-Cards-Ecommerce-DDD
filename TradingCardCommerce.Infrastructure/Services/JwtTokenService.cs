using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using TradingCardCommerce.Application.Services;
using TradingCardCommerce.Domain.Entities;

namespace TradingCardCommerce.Infrastructure.Services;

/// <summary>
/// Implementation of JWT token service.
/// 
/// JWT TOKEN IMPLEMENTATION DETAILS:
/// =================================
/// This service creates and validates JWT tokens using the industry-standard
/// JWT library (System.IdentityModel.Tokens.Jwt).
/// 
/// Token Claims:
/// - User ID: Identifies the user
/// - Username: For display purposes
/// - Role: For authorization (RBAC)
/// - Email: Additional user identification
/// 
/// Security Features:
/// - Signed with HMAC SHA256 algorithm
/// - Secret key from configuration (should be strong in production)
/// - Expiration time (default 1 hour)
/// - Token cannot be tampered with (signature validation)
/// </summary>
public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _configuration;
    private readonly string _secretKey;
    private readonly string _issuer;
    private readonly string _audience;
    private readonly int _expirationMinutes;

    public JwtTokenService(IConfiguration configuration)
    {
        _configuration = configuration;
        
        // Get JWT settings from configuration
        // In production, use strong secret keys (at least 32 characters)
        _secretKey = _configuration["Jwt:SecretKey"] 
            ?? throw new InvalidOperationException("JWT SecretKey is not configured");
        _issuer = _configuration["Jwt:Issuer"] ?? "TradingCardCommerce";
        _audience = _configuration["Jwt:Audience"] ?? "TradingCardCommerce";
        
        // RUNTIME ERROR PREVENTION: Use TryParse instead of int.Parse
        // ===========================================================
        // int.Parse will throw FormatException if value is not a valid integer.
        // int.TryParse safely handles invalid values without throwing exceptions.
        var expirationMinutesString = _configuration["Jwt:ExpirationMinutes"] ?? "60";
        if (!int.TryParse(expirationMinutesString, out var expirationMinutesConfig) || expirationMinutesConfig <= 0)
        {
            // If invalid value provided, use default
            _expirationMinutes = 60;
        }
        else
        {
            _expirationMinutes = expirationMinutesConfig;
        }
    }

    public string GenerateToken(User user)
    {
        // Create token claims
        // Claims are key-value pairs stored in the token
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.Username),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Role, user.Role), // Role for RBAC
            new Claim("FullName", user.FullName)
        };

        // Create signing credentials
        // HMAC SHA256 is a symmetric algorithm (same key for signing and validation)
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_secretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Create token descriptor
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_expirationMinutes),
            Issuer = _issuer,
            Audience = _audience,
            SigningCredentials = credentials
        };

        // Generate token
        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        // Return token as string
        return tokenHandler.WriteToken(token);
    }

    public Guid? ValidateToken(string token)
    {
        try
        {
            var tokenHandler = new JwtSecurityTokenHandler();
            var key = Encoding.UTF8.GetBytes(_secretKey);

            var validationParameters = new TokenValidationParameters
            {
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(key),
                ValidateIssuer = true,
                ValidIssuer = _issuer,
                ValidateAudience = true,
                ValidAudience = _audience,
                ValidateLifetime = true, // Check if token is expired
                ClockSkew = TimeSpan.Zero // No tolerance for expiration time
            };

            // Validate token
            var principal = tokenHandler.ValidateToken(token, validationParameters, out SecurityToken validatedToken);

            // Extract user ID from claims
            var userIdClaim = principal.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim != null && Guid.TryParse(userIdClaim.Value, out var userId))
            {
                return userId;
            }

            return null;
        }
        catch
        {
            // Token is invalid (expired, tampered, etc.)
            return null;
        }
    }
}

