using Core.Application.Features.CancellationReasons.Dto;
using MediatR;

namespace Core.Application.Features.CancellationReasons.Queries.GetProviderCancelationReasons
{
    public sealed record GetProviderCancelationReasonQuery : IRequest<IReadOnlyList<GetUserCancelationReasonDto>>;
}
