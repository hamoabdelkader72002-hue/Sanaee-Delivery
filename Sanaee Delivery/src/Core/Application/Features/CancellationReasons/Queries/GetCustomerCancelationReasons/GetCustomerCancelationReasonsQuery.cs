using Core.Application.Features.CancellationReasons.Dto;
using MediatR;

namespace Core.Application.Features.CancellationReasons.Queries.GetCustomerCancelationReasons
{
    public sealed record GetCustomerCancelationReasonsQuery : IRequest<IReadOnlyList<GetUserCancelationReasonDto>>;
}
