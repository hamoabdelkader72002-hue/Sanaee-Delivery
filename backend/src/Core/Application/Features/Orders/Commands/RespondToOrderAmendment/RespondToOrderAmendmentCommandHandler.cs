using Core.Domain.Time;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Common.Contracts;

namespace Core.Application.Features.Orders.Commands.RespondToOrderAmendment
{
    public sealed class RespondToOrderAmendmentCommandHandler(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        ICurrentUserService currentUser) : IRequestHandler<RespondToOrderAmendmentCommand>
    {
        public async Task Handle(RespondToOrderAmendmentCommand request, CancellationToken cts)
        {
            var amendment = await unitOfWork.Repository<OrderAmendment>().GetByIdAsync(request.AmendmentId, cts)
                            ?? throw new NotFoundException(nameof(OrderAmendment), request.AmendmentId);

            if (amendment.Status != AmendmentStatus.Pending)
                throw new DomainException("تمت معالجة طلب التعديل مسبقاً.");

            var order = await unitOfWork.Repository<Order>().GetByIdAsync(amendment.OrderId, cts)
                        ?? throw new NotFoundException(nameof(Order), amendment.OrderId);

            var actorId = currentUser.GetRequiredUserId();

            var providerUserId = await ResolveProviderUserIdAsync(order, cts);
            var expectedResponderId = amendment.RequestedByRole == AmendmentRequesterRole.Provider
                ? order.UserId
                : providerUserId;

            if (actorId != expectedResponderId && !currentUser.IsInRole(nameof(UserType.Admin)))
                throw new ForbiddenAccessException("الموافقة على التعديل متاحة للطرف الآخر في الطلب فقط.");

            if (request.Approve)
            {
                amendment.Approve(actorId, request.Note);
                order.ApplyAmendment(amendment.NewAmount);
            }
            else
            {
                amendment.Reject(actorId, request.Note);
            }

            await unitOfWork.Repository<AuditLog>().AddAsync(new AuditLog
            {
                EntityName = EntityName.OrderAmendment,
                EntityId = amendment.AmendmentId,
                Action = request.Approve ? ActionType.AmendmentApproved : ActionType.AmendmentRejected,
                Reason = request.Approve
                    ? $"الموافقة على تعديل اتفاق الطلب #{order.Id} إلى {amendment.NewAmount:N2}"
                    : $"رفض تعديل اتفاق الطلب #{order.Id}",
                PerformedById = actorId,
                IsSelfAction = true,
                CreatedDate = SystemClock.UtcNow
            }, cts);

            try
            {
                await unitOfWork.CompleteAsync(cts);
            }
            catch (DbUpdateConcurrencyException)
            {
                throw new ConflictException(
                    "تمت معالجة طلب التعديل من عملية أخرى في نفس اللحظة. أعد تحميل البيانات.");
            }

            await notificationService.SendPushAsync(
                amendment.RequestedByUserId,
                request.Approve ? "تمت الموافقة على تعديل الاتفاق" : "تم رفض تعديل الاتفاق",
                request.Approve
                    ? $"وافق الطرف الآخر على تعديل قيمة الطلب #{order.Id} إلى {amendment.NewAmount:N2}."
                    : $"تم رفض طلب تعديل قيمة الطلب #{order.Id}.");
        }

        private async Task<int> ResolveProviderUserIdAsync(Order order, CancellationToken cts)
        {
            if (order.AcceptedOfferId is null)
                throw new DomainException("لا يمكن تعديل الاتفاق قبل اعتماد عرض.");

            var offer = await unitOfWork.Repository<Offer>().GetByIdAsync(order.AcceptedOfferId.Value, cts)
                        ?? throw new NotFoundException(nameof(Offer), order.AcceptedOfferId.Value);

            var provider = await unitOfWork.Repository<Provider>().GetByIdAsync(offer.ProviderId, cts)
                           ?? throw new NotFoundException(nameof(Provider), offer.ProviderId);

            return provider.UserId;
        }
    }
}
