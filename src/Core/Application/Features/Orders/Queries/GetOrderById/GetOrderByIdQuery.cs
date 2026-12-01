

using Core.Application.Features.Orders.Dtos;
using MediatR;

namespace Core.Application.Features.Orders.Queries.GetOrderById
{
    public sealed record GetOrderByIdQuery(int OrderId) : IRequest<GetOrderDto>;
}
