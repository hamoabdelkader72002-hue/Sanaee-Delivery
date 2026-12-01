using Core.Application.Features.Reviews.Dto;
using MediatR;

namespace Core.Application.Features.Reviews.Queries.GetReviewsByRevieweeId
{
    public sealed record GetReviewsByRevieweeIdQuery(int RevieweeId) : IRequest<IReadOnlyList<GetReviewsByRevieweeIdDto>>;
}
