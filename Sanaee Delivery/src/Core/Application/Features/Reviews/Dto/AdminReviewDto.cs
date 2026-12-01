using Core.Domain.Enums;

namespace Core.Application.Features.Reviews.Dto
{
    /// <summary>
    /// تقييم كما تعرضه لوحة الإدارة: أطراف التقييم، الطلب المرتبط،
    /// اتجاه التقييم (عميل ← مزوّد أو مزوّد ← عميل)، وحالة الحذف الناعم.
    /// </summary>
    public class AdminReviewDto
    {
        public int ReviewId { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsEdited { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }

        // صاحب التقييم (من كتبه)
        public int ReviewerId { get; set; }
        public string ReviewerFirstName { get; set; } = string.Empty;
        public string ReviewerLastName { get; set; } = string.Empty;
        public string ReviewerEmail { get; set; } = string.Empty;
        public UserType ReviewerType { get; set; }

        // الطرف الذي استلم التقييم
        public int RevieweeId { get; set; }
        public string RevieweeFirstName { get; set; } = string.Empty;
        public string RevieweeLastName { get; set; } = string.Empty;
        public string RevieweeEmail { get; set; } = string.Empty;
        public UserType RevieweeType { get; set; }

        // الطلب الذي جاء منه التقييم
        public int OrderId { get; set; }
        public OrderStatus OrderStatus { get; set; }
        public decimal OrderAgreedAmount { get; set; }

        public int CustomerId { get; set; }
        public string CustomerFirstName { get; set; } = string.Empty;
        public string CustomerLastName { get; set; } = string.Empty;

        public int? ProviderId { get; set; }
        public int? ProviderUserId { get; set; }
        public string? ProviderFirstName { get; set; }
        public string? ProviderLastName { get; set; }

        public bool IsClientReviewed { get; set; }
        public bool IsProviderReviewed { get; set; }

        /// <summary>CustomerToProvider أو ProviderToCustomer أو Unknown.</summary>
        public string Direction { get; set; } = "Unknown";
    }
}
