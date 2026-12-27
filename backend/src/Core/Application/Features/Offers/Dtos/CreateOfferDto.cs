namespace Core.Application.Features.Offers.Dtos
{
    public class CreateOfferDto
    {
        public int orderId { get; set; }
        public string? notes { get; set; }
        public decimal laborCost { get; set; }
        public DateTime arrivalTime { get; set; }
        public decimal? materialCost { get; set; }
    }
}
