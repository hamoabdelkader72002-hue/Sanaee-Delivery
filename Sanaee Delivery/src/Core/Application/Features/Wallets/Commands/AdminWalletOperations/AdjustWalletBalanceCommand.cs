using MediatR;

namespace Core.Application.Features.Wallets.Commands.AdminWalletOperations
{
    /// <summary>
    /// تعديل رصيد محفظة من لوحة الإدارة (إيداع أو خصم) مع تسجيل حركة في المحفظة.
    /// يُرجع الرصيد الجديد.
    /// </summary>
    public sealed record AdjustWalletBalanceCommand(
        int WalletId,
        decimal Amount,
        bool IsDeposit,
        int AdminId,
        string? Note) : IRequest<decimal>;
}
