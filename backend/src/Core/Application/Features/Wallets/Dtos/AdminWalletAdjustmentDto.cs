namespace Core.Application.Features.Wallets.Dtos
{
    /// <summary>طلب تعديل رصيد محفظة من لوحة الإدارة.</summary>
    public class AdminWalletAdjustmentDto
    {
        public decimal Amount { get; set; }
        public string? Note { get; set; }
    }
}
