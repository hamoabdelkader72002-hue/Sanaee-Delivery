using MediatR;

namespace Core.Application.Features.Reviews.Commands.UpdateReview
{
    public sealed record UpdateReviewCommand(
        int ReviewId,
        int ReviewerId,
        int? Rating,
        string? Comment) : IRequest;
}
