namespace TradingCardCommerce.Application.DTOs;

/// <summary>
/// DTO for login response.
/// Contains the JWT token and user information after successful authentication.
/// </summary>
public class LoginResponseDto
{
    /// <summary>
    /// JWT (JSON Web Token) for authentication.
    /// 
    /// JWT AUTHENTICATION EXPLANATION:
    /// ===============================
    /// JWT is a stateless authentication mechanism - the server doesn't need to store sessions.
    /// 
    /// How JWT Works:
    /// 1. User logs in with credentials
    /// 2. Server validates credentials
    /// 3. Server creates JWT token containing user info (ID, role, etc.)
    /// 4. Server signs token with secret key
    /// 5. Client stores token (usually in localStorage or cookie)
    /// 6. Client sends token in Authorization header: "Bearer {token}"
    /// 7. Server validates token signature on each request
    /// 
    /// JWT Structure:
    /// - Header: Algorithm and token type
    /// - Payload: User claims (ID, role, expiration, etc.)
    /// - Signature: Ensures token hasn't been tampered with
    /// 
    /// Benefits:
    /// 1. Stateless: No server-side session storage needed
    /// 2. Scalable: Works across multiple servers (no shared session store)
    /// 3. Portable: Token contains all user info (no database lookup needed)
    /// 4. Secure: Signed with secret key (cannot be tampered with)
    /// 
    /// Security Considerations:
    /// - Token expires after set time (e.g., 1 hour)
    /// - Stored securely on client (HttpOnly cookie preferred)
    /// - HTTPS required in production
    /// - Secret key must be kept secure
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Token expiration time (when the token becomes invalid).
    /// </summary>
    public DateTime ExpiresAt { get; set; }

    /// <summary>
    /// User information.
    /// </summary>
    public UserDto User { get; set; } = null!;
}

