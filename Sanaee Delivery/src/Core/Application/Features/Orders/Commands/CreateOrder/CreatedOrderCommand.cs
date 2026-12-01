using Core.Application.Features.Orders.Dtos;
using MediatR;

namespace Core.Application.Features.Orders.Commands.CreateOrder
{
    public sealed record CreatedOrderCommand
        (
            CreateOrderDto dto,
            int UserId

        ) : IRequest<int>;
}
