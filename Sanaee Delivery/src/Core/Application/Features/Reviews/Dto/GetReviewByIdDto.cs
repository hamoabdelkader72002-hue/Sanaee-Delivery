using Core.Domain.Enums;

namespace Application.Features.Reviews.Dto
{
    public class GetReviewByIdDto
    {
        public int ReviewId { get; set; }
        public int Rating { get; set; }
        public string? Comment { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime? UpdatedAt { get; set; }
        public bool IsEdited { get; set; }
        public int RevieweeId { get; set; }

        public int ReviewerId { get; set; }
        public string ReviewerFirstName { get; set; } = string.Empty;
        public string ReviewerLastName { get; set; } = string.Empty;
        public string ReviewerEmail { get; set; } = string.Empty;
        public UserType ReviewerType { get; set; }

        public int OrderId { get; set; }
    }
}
