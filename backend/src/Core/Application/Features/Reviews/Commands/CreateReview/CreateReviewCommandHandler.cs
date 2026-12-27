using Core.Domain.Time;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Features.Reviews.Dto;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Common.Contracts;

namespace Core.Application.Features.Reviews.Commands.CreateReview
{
    public class CreateReviewCommandHandler(
        IUnitOfWork unitOfWork,
        IReviewWorkflowService reviewWorkflow,
        ICurrentUserService currentUser) : IRequestHandler<CreateReviewCommand, int>
    {
        public async Task<int> Handle(CreateReviewCommand request, CancellationToken cts)
        {
            var order = await reviewWorkflow.GetOrderForReviewAsync(request.dto.OrderId, cts);

            if (order.Status != OrderStatus.Completed)
                throw new BadRequestException("لا يمكن تقييم طلب غير مكتمل.");

            if (request.ReviewerId != currentUser.GetRequiredUserId())
                throw new ForbiddenAccessException("لا تمتلك الصلاحية لهذا الاجراء");

            var providerUserId = reviewWorkflow.GetProviderUserId(order);
            var isCustomerReview = request.ReviewerId == order.UserId;
            var isProviderReview = providerUserId.HasValue && request.ReviewerId == providerUserId.Value;

            if (!isCustomerReview && !isProviderReview)
                throw new ForbiddenAccessException("المراجِع ليس طرفًا في هذا الطلب.");

            if (!providerUserId.HasValue)
                throw new BadRequestException("لا يمكن تقييم طلب لا يحتوي على مزود معتمد.");

            var expectedRevieweeId = isCustomerReview ? providerUserId.Value : order.UserId;

            if (request.dto.RevieweeId != expectedRevieweeId)
                throw new BadRequestException("المستهدَف بالتقييم ليس الطرف الآخر في الطلب.");

            var alreadyReviewed = await unitOfWork.Repository<Review>()
                .GetQueryable()
                .AnyAsync(r => r.OrderId == order.Id && r.ReviewerId == request.ReviewerId, cts);

            if (alreadyReviewed)
                throw new ConflictException("تم إرسال تقييم لهذا الطلب من نفس المستخدم بالفعل.");

            var review = new Review
            {
                Rating = request.dto.Rating,
                Comment = request.dto.Comment,
                RevieweeId = expectedRevieweeId,
                ReviewerId = request.ReviewerId,
                OrderId = order.Id,
                CreatedAt = SystemClock.UtcNow
            };

            await unitOfWork.Repository<Review>().AddAsync(review, cts);

            reviewWorkflow.SetOrderReviewFlag(order, request.ReviewerId, reviewed: true);
            await reviewWorkflow.RecalculateUserRatingAsync(
                expectedRevieweeId,
                cts,
                addRating: review.Rating);

            await unitOfWork.CompleteAsync(cts);

            return review.ReviewId;
        }
    }
}
