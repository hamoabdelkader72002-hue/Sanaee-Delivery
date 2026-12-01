using MediatR;

namespace Core.Application.Features.Wallets.Commands.AdminWalletOperations
{
    /// <summary>تجميد أو إعادة تفعيل محفظة من لوحة الإدارة مع تسجيل العملية في سجل التدقيق.</summary>
    public sealed record ChangeWalletStatusCommand(
        int WalletId,
        bool Activate,
        int AdminId,
        string IpAddress,
        string UserAgent) : IRequest;
}
