using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Reviews.Commands.DeleteReviewByAdmin
{
    public sealed class DeleteReviewByAdminCommandHandler(
        IUnitOfWork unitOfWork,
        IReviewWorkflowService reviewWorkflow) : IRequestHandler<DeleteReviewByAdminCommand>
    {
        public async Task Handle(DeleteReviewByAdminCommand request, CancellationToken cts)
        {
            var review = await unitOfWork.Repository<Review>()
                .GetQueryable()
                .FirstOrDefaultAsync(r => r.ReviewId == request.ReviewId, cts);

            if (review is null)
                throw new NotFoundException(nameof(Review), request.ReviewId);

            var order = await reviewWorkflow.GetOrderForReviewAsync(review.OrderId, cts);

            unitOfWork.Repository<Review>().Delete(review);
            reviewWorkflow.SetOrderReviewFlag(order, review.ReviewerId, reviewed: false);

            await reviewWorkflow.RecalculateUserRatingAsync(
                review.RevieweeId,
                cts,
                excludeReviewId: review.ReviewId);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
