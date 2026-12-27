using Core.Application.Features.UserPhones.Dto;

namespace Core.Application.Features.Providers.Dtos
{
    /// <summary>
    /// بيانات المزوّد العامة (للعميل/المزوّد) — بدون الرقم القومي.
    /// </summary>
    public class ProviderPublicDto
    {
        public int ProviderId { get; set; }
        public int UserId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public IReadOnlyList<GetUserPhonesDto> Phones { get; set; } = [];
        public float? AverageRating { get; set; }
        public int? TotalReviewCount { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsProviderAvailable { get; set; }
        public IReadOnlyList<CategoryDtoHelper> Categories { get; set; } = [];
    }
}