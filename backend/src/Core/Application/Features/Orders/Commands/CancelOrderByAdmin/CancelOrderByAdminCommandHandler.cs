using Core.Domain.Time;
using Core.Application.Common.Auditing;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Application.Common.Contracts;

namespace Core.Application.Features.Orders.Commands.CancelOrderByAdmin
{
    public sealed class CancelOrderByAdminCommandHandler(
        IUnitOfWork unitOfWork,
        OrderRefundService refundService,
        ICurrentUserService currentUser,
        IAuditContext? auditContext = null) : IRequestHandler<CancelOrderByAdminCommand>
    {
        public async Task Handle(CancelOrderByAdminCommand request, CancellationToken cts)
        {
            var order =
                await unitOfWork.Repository<Order>().GetByIdAsync(request.OrderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            OwnershipGuard.EnsureOwner(currentUser, order.UserId, nameof(Order), order.Id);
            OwnershipGuard.EnsureRole(currentUser, UserType.Admin);

            // تحميل العرض المقبول حتى يصل معرّف المزوّد إلى أحداث الإلغاء والإشعارات.
            if (order.AcceptedOfferId is int offerId && order.Offer is null)
                order.Offer = await unitOfWork.Repository<Offer>().GetByIdAsync(offerId, cts);

            // الإدارة هي الفاعل الحقيقي هنا؛ لا يجوز تسجيل العميل بدلًا منها.
            var actorId = await AuditActorResolver.ResolveRequiredAsync(
                unitOfWork,
                currentUser.GetRequiredUserId(),
                auditContext,
                cts,
                "معرّف الإدارة (AdminId) مطلوب لإلغاء الطلب من لوحة التحكم.");

            var actorRole = UserType.Admin;

            order.CancelByAdmin(
                request.ReasonId,
                request.IssueRefund,
                actorId,
                auditContext?.IpAddress,
                auditContext?.UserAgent);

            // الإدارة تتحكم في استرداد الدفعات الناجحة، لكن الدفعات المعلّقة
            // والنزاعات تُغلق دائمًا حتى لا يبقى سجل دفع معلّق على طلب ملغى.
            await refundService.RefundOrderPaymentsAsync(
                order,
                performedByUserId: actorId,
                isSelfAction: false,
                reason: BuildReason(request.Notes),
                cts,
                refundSuccessfulPayments: request.IssueRefund);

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

        private static string BuildReason(string? notes)
            => string.IsNullOrWhiteSpace(notes)
                ? "إلغاء الطلب بواسطة الإدارة"
                : $"إلغاء الطلب بواسطة الإدارة — {notes.Trim()}";
    }
}
