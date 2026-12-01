using Core.Domain.Enums;

namespace Core.Application.Features.Orders.Dtos
{
    public class OrderAmendmentDto
    {
        public int AmendmentId { get; set; }
        public int OrderId { get; set; }

        public decimal OldAmount { get; set; }
        public decimal NewAmount { get; set; }
        public decimal LaborCost { get; set; }
        public decimal? MaterialCost { get; set; }

        public string Reason { get; set; } = string.Empty;
        public string? Photos { get; set; }

        public AmendmentStatus Status { get; set; }
        public AmendmentRequesterRole RequestedByRole { get; set; }
        public int RequestedByUserId { get; set; }
        public string RequestedByName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }

        public DateTime? RespondedAt { get; set; }
        public int? RespondedByUserId { get; set; }
        public string? RespondedByName { get; set; }
        public string? ResponseNote { get; set; }
    }
}
