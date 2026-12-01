using Core.Application.Features.CancellationReasons.Dto;
using MediatR;

namespace Core.Application.Features.CancellationReasons.Queries.GetAdminCancelationReasons
{
    public sealed record GetAdminCancelationReasonsQuery : IRequest<IReadOnlyList<GetUserCancelationReasonDto>>;
}
