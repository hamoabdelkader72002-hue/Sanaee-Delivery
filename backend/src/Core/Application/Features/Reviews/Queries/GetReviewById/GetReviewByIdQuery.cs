using Application.Features.Reviews.Dto;
using MediatR;

namespace Core.Application.Features.Reviews.Queries.GetReviewById
{
    public sealed record GetReviewByIdQuery(int ReviewId) : IRequest<GetReviewByIdDto>;
}
