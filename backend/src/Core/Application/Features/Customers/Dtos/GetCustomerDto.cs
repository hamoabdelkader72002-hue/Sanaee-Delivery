using Core.Application.Features.UserPhones.Dto;

namespace Core.Application.Features.Customers.Dtos
{
    public class GetCustomerDto
    {
        public int UserId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public IReadOnlyList<GetUserPhonesDto> Phones { get; set; } = [];
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public float? AverageRating { get; set; }
        public int? TotalReviewCount { get; set; }
        public bool IsDeleted { get; set; }
        public bool IsActive { get; set; }
    }
}
