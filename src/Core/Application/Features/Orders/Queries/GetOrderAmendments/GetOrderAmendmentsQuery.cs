using MediatR;

namespace Core.Application.Features.Orders.Queries.GetOrderAmendments
{
    public sealed record GetOrderAmendmentsQuery(int OrderId) : IRequest<List<Dtos.OrderAmendmentDto>>;
}
