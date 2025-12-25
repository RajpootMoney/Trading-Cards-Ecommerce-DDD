using MediatR;
using TradingCardCommerce.Application.DTOs;

namespace TradingCardCommerce.Application.Commands;

/// <summary>
/// Command to authenticate a user and generate JWT token.
/// </summary>
public class LoginCommand : IRequest<LoginResponseDto>
{
    public string UsernameOrEmail { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
}

