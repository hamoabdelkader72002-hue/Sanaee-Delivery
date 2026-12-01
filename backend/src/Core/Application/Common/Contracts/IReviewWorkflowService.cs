using Core.Domain.Entities;

namespace Core.Application.Common.Contracts
{
    /// <summary>
    /// عمليات مشتركة بين إنشاء/تعديل/حذف/استعادة التقييم:
    /// التحقق من أطراف الطلب، مزامنة أعلام المراجعة، وإعادة احتساب تقييم المستخدم.
    /// </summary>
    public interface IReviewWorkflowService
    {
        Task<Order> GetOrderForReviewAsync(int orderId, CancellationToken cts);

        int? GetProviderUserId(Order order);

        bool SetOrderReviewFlag(Order order, int reviewerId, bool reviewed);

        Task RecalculateUserRatingAsync(
            int userId,
            CancellationToken cts,
            int? addRating = null,
            int? excludeReviewId = null);
    }
}
