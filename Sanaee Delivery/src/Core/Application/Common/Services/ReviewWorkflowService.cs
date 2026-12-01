using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Common.Services
{
    public class ReviewWorkflowService(IUnitOfWork unitOfWork) : IReviewWorkflowService
    {
        public async Task<Order> GetOrderForReviewAsync(int orderId, CancellationToken cts)
        {
            var order = await unitOfWork.Repository<Order>()
                .GetQueryable()
                .Include(o => o.Offer)
                    .ThenInclude(offer => offer!.Provider)
                        .ThenInclude(provider => provider.User)
                .FirstOrDefaultAsync(o => o.Id == orderId, cts);

            return order ?? throw new NotFoundException(nameof(Order), orderId);
        }

        public int? GetProviderUserId(Order order) => order.Offer?.Provider?.UserId;

        /// <summary>
        /// يضبط علم المراجعة المناسب للطرف الذي كتب التقييم.
        /// يرجع false إذا لم يكن المراجِع طرفًا في الطلب.
        /// </summary>
        public bool SetOrderReviewFlag(Order order, int reviewerId, bool reviewed)
        {
            if (reviewerId == order.UserId)
            {
                order.IsClientReviewed = reviewed;
                return true;
            }

            var providerUserId = GetProviderUserId(order);
            if (providerUserId.HasValue && reviewerId == providerUserId.Value)
            {
                order.IsProviderReviewed = reviewed;
                return true;
            }

            return false;
        }

        /// <summary>
        /// يعيد احتساب متوسط التقييم وعدد التقييمات النشطة للمستخدم.
        /// يمكن إضافة تقييم غير محفوظ بعد (إنشاء/استعادة) أو استبعاد تقييم
        /// موجود في قاعدة البيانات (تعديل/حذف) قبل الحفظ.
        /// </summary>
        public async Task RecalculateUserRatingAsync(
            int userId,
            CancellationToken cts,
            int? addRating = null,
            int? excludeReviewId = null)
        {
            var ratingsQuery = unitOfWork.Repository<Review>()
                .GetQueryable()
                .AsNoTracking()
                .Where(r => r.RevieweeId == userId);

            if (excludeReviewId.HasValue)
                ratingsQuery = ratingsQuery.Where(r => r.ReviewId != excludeReviewId.Value);

            var stats = await ratingsQuery
                .GroupBy(r => r.RevieweeId)
                .Select(g => new
                {
                    Count = g.Count(),
                    Sum = g.Sum(r => (long)r.Rating)
                })
                .FirstOrDefaultAsync(cts);

            var count = stats?.Count ?? 0;
            var sum = stats?.Sum ?? 0;

            if (addRating.HasValue)
            {
                count++;
                sum += addRating.Value;
            }

            var user = await unitOfWork.Repository<User>().GetByIdAsync(userId, cts);
            if (user is null)
                return;

            user.TotalReviewCount = count;
            user.AverageRating = count == 0
                ? 0f
                : (float)Math.Round(sum / (double)count, 2);
        }
    }
}
