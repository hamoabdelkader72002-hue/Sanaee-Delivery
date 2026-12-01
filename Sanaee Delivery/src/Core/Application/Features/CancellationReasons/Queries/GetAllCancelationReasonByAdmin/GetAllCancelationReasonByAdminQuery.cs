using Core.Domain.Entities;
using MediatR;


namespace Core.Application.Features.CancellationReasons.Queries.GetAllCancelationReasonByAdmin
{
    public sealed record GetAllCancelationReasonByAdminQuery : IRequest<IReadOnlyList<CancelationReason>>;
}
