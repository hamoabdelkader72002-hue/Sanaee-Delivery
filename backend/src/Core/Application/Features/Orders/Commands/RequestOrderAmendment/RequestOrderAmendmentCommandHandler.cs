using Application.Common.Contracts;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Utilities;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Orders.Commands.RequestOrderAmendment
{
    public sealed class RequestOrderAmendmentCommandHandler(
        IUnitOfWork unitOfWork,
        INotificationService notificationService,
        ICurrentUserService currentUser) : IRequestHandler<RequestOrderAmendmentCommand, int>
    {
        public async Task<int> Handle(RequestOrderAmendmentCommand request, CancellationToken cts)
        {
            var order = await unitOfWork.Repository<Order>().GetByIdAsync(request.OrderId, cts)
                        ?? throw new NotFoundException(nameof(Order), request.OrderId);

            if (order.Status is not (OrderStatus.OfferAccepted or OrderStatus.InProgress))
                throw new DomainException("لا يمكن تعديل الاتفاق إلا لطلب تم قبول عرضه ولم يكتمل بعد.");

            var providerUserId = await ResolveProviderUserIdAsync(order, cts);

            await EnsureRequesterCanAmendAsync(request, order, providerUserId, currentUser, cts);

            var hasPending = await unitOfWork.Repository<OrderAmendment>().GetQueryable()
                .AnyAsync(a => a.OrderId == order.Id && a.Status == AmendmentStatus.Pending, cts);

            if (hasPending)
                throw new DomainException("يوجد طلب تعديل معلّق على هذا الطلب. يجب البت فيه أولاً.");

            var actorId = currentUser.GetRequiredUserId();

            var amendment = new OrderAmendment(
                order.Id,
                order.AgreedAmount,
                request.LaborCost,
                request.MaterialCost,
                request.Reason,
                request.Photos,
                request.RequestedByRole,
                actorId);

            if (amendment.NewAmount == order.AgreedAmount)
                throw new DomainException("قيمة الاتفاق الجديدة مطابقة للقيمة الحالية.");

            await unitOfWork.Repository<OrderAmendment>().AddAsync(amendment, cts);

            try
            {
                await unitOfWork.CompleteAsync(cts);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
            {
                // الفهرس الفريد المفلتر منع وجود طلبَي تعديل معلّقين لنفس الطلب.
                throw new ConflictException(
                    "يوجد طلب تعديل معلّق على هذا الطلب. يجب البت فيه أولاً.");
            }

            var counterpartUserId = request.RequestedByRole == AmendmentRequesterRole.Provider
                ? order.UserId
                : providerUserId;

            await notificationService.SendPushAsync(
                counterpartUserId,
                "طلب تعديل اتفاق",
                $"تم طلب تعديل قيمة الطلب #{order.Id} إلى {amendment.NewAmount:N2}. يرجى المراجعة والموافقة أو الرفض.");

            return amendment.AmendmentId;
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

        private async Task EnsureRequesterCanAmendAsync(
            RequestOrderAmendmentCommand request,
            Order order,
            int providerUserId,
            ICurrentUserService currentUser,
            CancellationToken cts)
        {
            switch (request.RequestedByRole)
            {
                case AmendmentRequesterRole.Customer:
                    if (currentUser.GetRequiredUserId() != order.UserId)
                        throw new ForbiddenAccessException("لا يمكن تعديل اتفاق طلب لا يخص هذا العميل.");
                    break;

                case AmendmentRequesterRole.Provider:
                    if (currentUser.GetRequiredUserId() != providerUserId)
                        throw new ForbiddenAccessException("لا يمكن تعديل اتفاق طلب لا يخص هذا المزوّد.");
                    break;

                case AmendmentRequesterRole.Admin:
                    var user = await unitOfWork.Repository<User>().GetByIdAsync(currentUser.GetRequiredUserId(), cts);
                    if (user is null || user.Type != UserType.Admin)
                        throw new ForbiddenAccessException("التعديل الإداري متاح لمشرف النظام فقط.");
                    break;

                default:
                    throw new DomainException("جهة طلب التعديل غير معروفة.");
            }
        }
    }
}
