using MediatR;
using TradingCardCommerce.Application.DTOs;
using TradingCardCommerce.Domain.Repositories;

namespace TradingCardCommerce.Application.Queries;

/// <summary>
/// Query handler for GetUserByIdQuery.
/// </summary>
public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDto?>
{
    private readonly IUserRepository _userRepository;

    public GetUserByIdQueryHandler(IUserRepository userRepository)
    {
        _userRepository = userRepository;
    }

    public async Task<UserDto?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        // RUNTIME ERROR PREVENTION: Validate request is not null
        // ======================================================
        if (request == null)
        {
            throw new ArgumentNullException(nameof(request), "Get user query cannot be null");
        }

        var user = await _userRepository.GetByIdAsync(request.UserId, cancellationToken);

        if (user == null)
            return null;

        // RUNTIME ERROR PREVENTION: Safe property access with null-coalescing
        // ====================================================================
        return new UserDto
        {
            Id = user.Id,
            Username = user.Username ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName ?? string.Empty,
            Balance = user.Balance,
            SellerRating = user.SellerRating,
            RatingCount = user.RatingCount,
            CreatedAt = user.CreatedAt
        };
    }
}

