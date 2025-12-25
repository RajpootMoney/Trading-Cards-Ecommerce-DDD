using MediatR;
using TradingCardCommerce.Application.DTOs;

namespace TradingCardCommerce.Application.Queries;

/// <summary>
/// Query to get a user by ID.
/// </summary>
public class GetUserByIdQuery : IRequest<UserDto?>
{
    public Guid UserId { get; set; }
}

