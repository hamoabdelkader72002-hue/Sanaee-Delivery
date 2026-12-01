using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.WalletTransactions.Commands.CreateWalletTransaction
{
    internal class CreateWalletTransactionCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<CreateWalletTransactionCommand, int>
    {
        public async Task<int> Handle(CreateWalletTransactionCommand request, CancellationToken cts)
        {
            var wallet = await unitOfWork.Repository<Wallet>().GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(w => w.WalletId == request.WalletId, cts)
                ?? throw new NotFoundException(nameof(Wallet), request.WalletId);

            // لا نسمح بإدخال قيد في دفتر الأستاذ دون تعديل الرصيد.
            // الأنواع التي تُنشأ آليًا من مسارات الدفع/الاسترداد لا تُقبل من هذا الـ endpoint.
            switch (request.Type)
            {
                case TransactionType.Deposit:
                case TransactionType.Refund:
                    wallet.CreditRefund(request.Amount);
                    break;

                case TransactionType.OrderEarning:
                    wallet.CreditEarning(request.Amount);
                    break;

                case TransactionType.Withdrawal:
                case TransactionType.OrderPayment:
                    try
                    {
                        wallet.Withdraw(request.Amount);
                    }
                    catch (InvalidOperationException ex)
                    {
                        throw new BadRequestException($"تعذّر خصم المبلغ من المحفظة: {ex.Message}");
                    }
                    break;

                case TransactionType.PlatformCommission:
                case TransactionType.ProviderPenalty:
                    wallet.WithdrawForPlatform(request.Amount);
                    break;

                case TransactionType.AdminAdjustment:
                    throw new BadRequestException(
                        "تعديل الرصيد الإداري له endpoint مخصص؛ لا تستخدم إنشاء حركة محفظة مباشرة.",
                        "USE_ADMIN_WALLET_ADJUSTMENT");

                default:
                    throw new BadRequestException(
                        "هذا النوع من الحركات يُنشأ تلقائيًا من مسار الدفع/الاسترداد ولا يُقبل يدويًا.",
                        "WALLET_TRANSACTION_TYPE_NOT_ALLOWED");
            }

            var walletTransaction = new WalletTransaction(
                request.Amount,
                request.Type,
                request.Description,
                wallet,
                request.OrderId);

            await unitOfWork.Repository<WalletTransaction>().AddAsync(walletTransaction, cts);
            await unitOfWork.CompleteAsync(cts);

            return walletTransaction.TransactionId;
        }
    }
}
