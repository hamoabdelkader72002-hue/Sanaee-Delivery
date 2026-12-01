

namespace Core.Application.Features.CancellationReasons.Dto
{
    public class GetUserCancelationReasonDto
    {
        public int ReasonId { get; set; }
        public string Text { get; set; } = string.Empty;

    }
}
