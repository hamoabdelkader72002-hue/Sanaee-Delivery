using Application.Common.Contracts;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Reviews.Commands.UpdateReview
{
    public sealed class UpdateReviewCommandHandler(
        IUnitOfWork unitOfWork,
        IReviewWorkflowService reviewWorkflow,
        ICurrentUserService currentUser) : IRequestHandler<UpdateReviewCommand>
    {
        public async Task Handle(UpdateReviewCommand request, CancellationToken cts)
        {
            var reviewerId = currentUser.GetRequiredUserId();

            var review = await unitOfWork.Repository<Review>()
                .GetQueryable()
                .FirstOrDefaultAsync(r => r.ReviewId == request.ReviewId, cts);

            if (review is null)
                throw new NotFoundException(nameof(Review), request.ReviewId);

            if (reviewerId != request.ReviewerId)
                throw new ForbiddenAccessException("لا يمكنك تعديل تقييم لم تكتبه.");

            if (review.ReviewerId != request.ReviewerId)
                throw new ForbiddenAccessException("لا يمكنك تعديل تقييم لم تكتبه.");

            var newRating = request.Rating ?? review.Rating;
            review.Update(newRating, request.Comment);

            await reviewWorkflow.RecalculateUserRatingAsync(
                review.RevieweeId,
                cts,
                addRating: review.Rating,
                excludeReviewId: review.ReviewId);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
