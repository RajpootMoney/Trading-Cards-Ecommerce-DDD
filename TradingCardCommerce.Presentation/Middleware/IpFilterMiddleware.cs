using Microsoft.AspNetCore.Http;
using System.Net;

namespace TradingCardCommerce.Presentation.Middleware;

/// <summary>
/// IP Filtering Middleware
/// =======================
/// Allows whitelisting or blacklisting IP addresses.
/// 
/// Use Cases:
/// - Whitelist: Restrict access to specific IPs (admin endpoints, internal services)
/// - Blacklist: Block known malicious IPs
/// 
/// Configuration:
/// - Whitelist: Only allow listed IPs (all others blocked)
/// - Blacklist: Block listed IPs (all others allowed)
/// 
/// Note: IP filtering can be bypassed by proxies/VPNs.
/// For production, consider using a WAF (Web Application Firewall) at infrastructure level.
/// </summary>
public class IpFilterMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IpFilterMiddleware> _logger;
    private readonly IpFilterOptions _options;

    public IpFilterMiddleware(RequestDelegate next, ILogger<IpFilterMiddleware> logger, IpFilterOptions options)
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
            _logger.LogWarning("Unable to determine client IP address");
            await _next(context);
            return;
        }

        // Check whitelist (if enabled)
        if (_options.WhitelistEnabled && _options.Whitelist.Any())
        {
            if (!IsIpAllowed(clientIp, _options.Whitelist))
            {
                _logger.LogWarning("IP {ClientIp} blocked - not in whitelist", clientIp);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Access denied: IP address not authorized");
                return;
            }
        }

        // Check blacklist (if enabled)
        if (_options.BlacklistEnabled && _options.Blacklist.Any())
        {
            if (IsIpAllowed(clientIp, _options.Blacklist))
            {
                _logger.LogWarning("IP {ClientIp} blocked - in blacklist", clientIp);
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                await context.Response.WriteAsync("Access denied: IP address blocked");
                return;
            }
        }

        await _next(context);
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
            // X-Forwarded-For can contain multiple IPs, take the first one
            // RUNTIME ERROR PREVENTION: Safe Split operation
            // ===============================================
            var parts = forwardedFor.Split(',');
            if (parts.Length > 0)
            {
                var ip = parts[0].Trim();
                if (IPAddress.TryParse(ip, out _))
                {
                    return ip;
                }
            }
        }

        // Check X-Real-IP header
        var realIp = context.Request.Headers?["X-Real-IP"].FirstOrDefault();
        if (!string.IsNullOrEmpty(realIp) && IPAddress.TryParse(realIp, out _))
        {
            return realIp;
        }

        // Fall back to connection remote IP
        return context.Connection?.RemoteIpAddress?.ToString() ?? string.Empty;
    }

    private bool IsIpAllowed(string ip, List<string> allowedIps)
    {
        if (string.IsNullOrEmpty(ip))
            return false;

        // RUNTIME ERROR PREVENTION: Use TryParse instead of Parse
        // =======================================================
        // IPAddress.Parse will throw FormatException if IP is invalid.
        // IPAddress.TryParse safely handles invalid IPs without throwing exceptions.
        if (!IPAddress.TryParse(ip, out var clientIp))
        {
            _logger.LogWarning("Invalid IP address format: {Ip}", ip);
            return false;
        }

        foreach (var allowedIp in allowedIps)
        {
            // Support CIDR notation (e.g., 192.168.1.0/24)
            // RUNTIME ERROR PREVENTION: Validate allowedIp is not null before Contains
            // ========================================================================
            if (string.IsNullOrEmpty(allowedIp))
            {
                continue; // Skip empty entries
            }

            if (allowedIp.Contains('/'))
            {
                var parts = allowedIp.Split('/');
                // RUNTIME ERROR PREVENTION: Validate split result has expected parts
                // =================================================================
                if (parts.Length >= 2 && IPAddress.TryParse(parts[0], out var networkIp))
                {
                    // RUNTIME ERROR PREVENTION: Validate prefix length range
                    // ======================================================
                    // CIDR prefix length must be between 0 and 32 (for IPv4) or 0 and 128 (for IPv6)
                    if (int.TryParse(parts[1], out var prefixLength) && prefixLength >= 0 && prefixLength <= 128)
                    {
                        if (IsIpInCidrRange(clientIp, networkIp, prefixLength))
                        {
                            return true;
                        }
                    }
                    else
                    {
                        _logger.LogWarning("Invalid CIDR prefix length: {PrefixLength} in {AllowedIp}", parts[1], allowedIp);
                    }
                }
            }
            // Exact IP match
            else if (IPAddress.TryParse(allowedIp, out var allowedIpAddress))
            {
                if (clientIp.Equals(allowedIpAddress))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private bool IsIpInCidrRange(IPAddress ip, IPAddress network, int prefixLength)
    {
        var ipBytes = ip.GetAddressBytes();
        var networkBytes = network.GetAddressBytes();

        if (ipBytes.Length != networkBytes.Length)
            return false;

        var bytesToCheck = prefixLength / 8;
        var bitsToCheck = prefixLength % 8;

        // Check full bytes
        for (int i = 0; i < bytesToCheck; i++)
        {
            if (ipBytes[i] != networkBytes[i])
                return false;
        }

        // Check partial byte
        if (bitsToCheck > 0 && bytesToCheck < ipBytes.Length)
        {
            var mask = (byte)(0xFF << (8 - bitsToCheck));
            if ((ipBytes[bytesToCheck] & mask) != (networkBytes[bytesToCheck] & mask))
                return false;
        }

        return true;
    }
}

/// <summary>
/// Configuration options for IP filtering
/// </summary>
public class IpFilterOptions
{
    public bool WhitelistEnabled { get; set; } = false;
    public List<string> Whitelist { get; set; } = new();
    public bool BlacklistEnabled { get; set; } = false;
    public List<string> Blacklist { get; set; } = new();
}

