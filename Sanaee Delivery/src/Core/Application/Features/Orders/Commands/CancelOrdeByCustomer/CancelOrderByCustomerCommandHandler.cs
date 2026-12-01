using Core.Domain.Time;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;

namespace Core.Application.Features.Orders.Commands.CancelOrderByCustomer
{
    public sealed class CancelOrderByCustomerCommandHandler(
        IUnitOfWork unitOfWork,
        OrderRefundService refundService) : IRequestHandler<CancelOrderByCustomerCommand>
    {
        public async Task Handle(CancelOrderByCustomerCommand request, CancellationToken cts)
        {
            var order =
                await unitOfWork.Repository<Order>().GetByIdAsync(request.OrderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            // تحميل العرض المقبول حتى يصل معرّف المزوّد إلى أحداث الإلغاء والإشعارات.
            await LoadAcceptedOfferAsync(order, cts);

            // الإلغاء الذاتي للعميل: الفاعل الافتراضي هو صاحب الطلب.
            var actorId = request.ActorId is > 0 ? request.ActorId.Value : order.UserId;
            var actorRole = request.ActorRole ?? UserType.Customer;

            if (actorRole != UserType.Customer)
                throw new BadRequestException("دور الفاعل في إلغاء العميل يجب أن يكون Customer.");

            order.CancelByCustomer(request.ReasonId);

            // الاسترداد التلقائي قبل الحفظ: إذا فشل لا يتم حفظ الإلغاء أصلاً.
            await refundService.RefundOrderPaymentsAsync(
                order,
                performedByUserId: actorId,
                isSelfAction: true,
                reason: BuildReason(request.Notes),
                cts);

            var orderStatusHistory = new OrderStatusHistory
            {
                Status = order.Status,
                Notes = request.Notes,
                CreatedAt = SystemClock.UtcNow,
                UserId = actorId,
                PerformedByType = actorRole,
                OrderId = request.OrderId,
                ReasonId = request.ReasonId,
            };

            await unitOfWork.Repository<OrderStatusHistory>().AddAsync(orderStatusHistory, cts);

            await unitOfWork.CompleteAsync(cts);
        }

        private async Task LoadAcceptedOfferAsync(Order order, CancellationToken cts)
        {
            if (order.AcceptedOfferId is int offerId && order.Offer is null)
                order.Offer = await unitOfWork.Repository<Offer>().GetByIdAsync(offerId, cts);
        }

        private static string BuildReason(string? notes)
            => string.IsNullOrWhiteSpace(notes)
                ? "إلغاء الطلب بواسطة العميل"
                : $"إلغاء الطلب بواسطة العميل — {notes.Trim()}";
    }
}
