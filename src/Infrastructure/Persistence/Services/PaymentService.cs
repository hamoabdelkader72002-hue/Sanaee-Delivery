using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Services;
using Core.Domain.Entities;

namespace Infrastructure.Persistence.Services
{
    /// <summary>
    /// واجهة استرداد تُستخدم من أحداث إلغاء الطلب.
    /// العمليات الأساسية أصبحت تُنفّذ مباشرة داخل أوامر الإلغاء،
    /// وهذه الخدمة تبقى شبكة أمان وتعمل بشكل متكرر بأمان (idempotent).
    /// </summary>
    public class PaymentService(
        IUnitOfWork unitOfWork,
        OrderRefundService refundService) : IPaymentService
    {
        public Task ProcessCustomerCancellationRefundAsync(int OrderId, object CustomerId)
        {
            var customerId = CustomerId is int id ? id : Convert.ToInt32(CustomerId);
            return RefundInternalAsync(OrderId, customerId, isSelfAction: true);
        }

        public Task RefundOrderAsync(int OrderId, int UserId)
            => RefundInternalAsync(OrderId, UserId, isSelfAction: false);

        private async Task RefundInternalAsync(int orderId, int performedByUserId, bool isSelfAction)
        {
            var order = await unitOfWork.Repository<Order>()
                .GetByIdAsync(orderId, CancellationToken.None);

            if (order is null)
                return;

            await refundService.RefundOrderPaymentsAsync(
                order,
                performedByUserId,
                isSelfAction,
                "استرداد تلقائي بسبب إلغاء الطلب",
                CancellationToken.None,
                refundSuccessfulPayments: true);

            await unitOfWork.CompleteAsync(CancellationToken.None);
        }
    }
}
