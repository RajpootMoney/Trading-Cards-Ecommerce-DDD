using MediatR;
using TradingCardCommerce.Application.DTOs;

namespace TradingCardCommerce.Application.Queries;

/// <summary>
/// Query to get all listings.
/// </summary>
public class GetAllListingsQuery : IRequest<IEnumerable<ListingDto>>
{
}

