using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Reviews.Commands.RestoreReviewByAdmin
{
    public sealed class RestoreReviewByAdminCommandHandler(
        IUnitOfWork unitOfWork,
        IReviewWorkflowService reviewWorkflow) : IRequestHandler<RestoreReviewByAdminCommand>
    {
        public async Task Handle(RestoreReviewByAdminCommand request, CancellationToken cts)
        {
            var review = await unitOfWork.Repository<Review>()
                .GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(r => r.ReviewId == request.ReviewId, cts);

            if (review is null)
                throw new NotFoundException(nameof(Review), request.ReviewId);

            if (!review.IsDeleted)
                return;

            var hasActiveReplacement = await unitOfWork.Repository<Review>()
                .GetQueryable()
                .AnyAsync(r =>
                    r.OrderId == review.OrderId &&
                    r.ReviewerId == review.ReviewerId &&
                    r.ReviewId != review.ReviewId, cts);

            if (hasActiveReplacement)
                throw new ConflictException("لا يمكن استعادة التقييم لوجود تقييم نشط آخر لنفس الطلب والمستخدم.");

            var order = await reviewWorkflow.GetOrderForReviewAsync(review.OrderId, cts);

            review.IsDeleted = false;
            review.DeletedAt = null;

            reviewWorkflow.SetOrderReviewFlag(order, review.ReviewerId, reviewed: true);

            await reviewWorkflow.RecalculateUserRatingAsync(
                review.RevieweeId,
                cts,
                addRating: review.Rating);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
