using MediatR;
using TradingCardCommerce.Application.DTOs;

namespace TradingCardCommerce.Application.Queries;

/// <summary>
/// Query to get all trading cards.
/// </summary>
public class GetAllTradingCardsQuery : IRequest<IEnumerable<TradingCardDto>>
{
}

