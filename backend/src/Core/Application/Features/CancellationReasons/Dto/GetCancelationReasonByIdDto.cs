
using Core.Domain.Enums;

namespace Application.Features.CancellationReasons.Dto
{
    public class GetCancelationReasonByIdDto
    {
        public int ReasonId { get; set; }
        public string Text { get; set; } = string.Empty;
        public UserType ApplicableTo { get; set; }
        public bool IsActive { get; set; }
    }
}
