using Core.Application.Features.Offers.Dtos;
using MediatR;

namespace Core.Application.Features.Offers.Queries.GetAllOffersForOrder
{
    public sealed record GetAllOffersForOrderQuery(int OrderId) : IRequest<IReadOnlyList<GetAllOffersForOrderDto>>;
}
