namespace Core.Application.Features.Providers.Dtos
{
    public class GetAllProvidersDto
    {
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public IReadOnlyList<string> Phones { get; set; } = [];
        public DateTime CreatedAt { get; set; }
        public float? AverageRating { get; set; }
        public int? TotalReviewCount { get; set; }
        public bool IsUserActive { get; set; }

        /// <summary>حساب المستخدم محذوف حذفًا ناعمًا؛ يظهر المزوّد للإدارة مع هذه العلامة.</summary>
        public bool IsUserDeleted { get; set; }


        public int ProviderId { get; set; }
        public string NationalNumberLast4 { get; set; } = string.Empty;
        public bool IsProviderAvailable { get; set; }
        public bool Verified { get; set; }


        public IReadOnlyList<GetAllProviderDtoHelper> Categories { get; set; } = [];
    }


    public class GetAllProviderDtoHelper
    {
        public int CategoryId { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
