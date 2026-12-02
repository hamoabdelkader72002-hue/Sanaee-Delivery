using Core.Domain.Enums;

namespace Core.Application.Features.Providers.Dtos
{
    public class GetProviderForAdminDto
    {
        // User Data
        public int UserId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;

        /// <summary>رقم هاتف المزوّد الافتراضي (أول رقم افتراضي ثم أي رقم).</summary>
        public string? PhoneNumber { get; set; }

        public float? AverageRating { get; set; }
        public int? TotalReviewCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsUserActive { get; set; }

        /// <summary>حساب المستخدم محذوف حذفًا ناعمًا.</summary>
        public bool IsUserDeleted { get; set; }


        // Provider Data
        public int ProviderId { get; set; }
        public string NationalNumber { get; set; } = string.Empty;
        public bool IsProviderAvailable { get; set; }

        public IReadOnlyList<CategoryDtoHelper> Categories { get; set; } = [];

    }
    public class CategoryDtoHelper
    {
        // Provider Category Data
        public int ProviderCategoryId { get; set; }
        public int YearsOfExperience { get; set; }


        // Category Data
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? IconUrl { get; set; }

        /// <summary>
        /// حالة تصريح العمل الخاص بالتصنيف: Pending/Approved/Rejected.
        /// null يعني تصنيفًا قديمًا يعتمد على تصريح العمل العام المعتمد.
        /// </summary>
        public DocumentStatus? WorkPermitStatus { get; set; }
    }

}
