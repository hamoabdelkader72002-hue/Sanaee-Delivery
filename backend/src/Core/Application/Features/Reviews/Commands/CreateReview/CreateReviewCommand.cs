using Core.Application.Features.Reviews.Dto;
using MediatR;

namespace Core.Application.Features.Reviews.Commands.CreateReview
{
    public sealed record CreateReviewCommand(int ReviewerId, CreateReviewDto dto) : IRequest<int>;
}
