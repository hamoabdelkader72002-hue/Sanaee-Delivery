

using Application.Features.CancellationReasons.Dto;
using MediatR;

namespace Core.Application.Features.CancellationReasons.Queries.GetCancelationReasonById
{
    public sealed record GetCancelationReasonByIdQuery(int ReasonId) : IRequest<GetCancelationReasonByIdDto>;
}
