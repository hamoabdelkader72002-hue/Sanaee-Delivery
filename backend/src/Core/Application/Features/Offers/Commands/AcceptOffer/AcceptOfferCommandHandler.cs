using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Offers.Commands.AcceptOffer
{
    public sealed class AcceptOfferCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser) : IRequestHandler<AcceptOfferCommand>
    {
        public async Task Handle(AcceptOfferCommand request, CancellationToken cts)
        {
            // نتجاوز الفلتر العام حتى نستطيع تمييز العرض المنتهي وإرجاع رسالة واضحة.
            var offer = await unitOfWork.Repository<Offer>()
                .GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(o => o.Id == request.OfferId, cts);

            if (offer is null)
                throw new NotFoundException(nameof(Offer), request.OfferId);

            var order = await unitOfWork.Repository<Order>().GetByIdAsync(offer.OrderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), offer.OrderId);

            // القبول للعميل صاحب الطلب فقط
            OwnershipGuard.EnsureOwner(currentUser, order.UserId, nameof(Order), order.Id);

            // 1. تثبيت قيمة الاتفاق = أجرة العمل + المواد
            var agreedAmount = offer.LaborCost + (offer.MaterialCost ?? 0);

            // يجب أن يكفي رصيد محفظة العميل لتغطية قيمة العرض قبل القبول.
            var customerWallet = await unitOfWork.Repository<Wallet>().GetQueryable()
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(w => w.UserId == order.UserId, cts);

            var availableBalance = customerWallet?.Balance ?? 0m;
            if (availableBalance < agreedAmount)
                throw new DomainException(
                    $"رصيد محفظتك غير كافٍ لقبول هذا العرض. المطلوب {agreedAmount:N2} ج.م والمتاح {availableBalance:N2} ج.م.");

            order.AcceptOffer(offer.Id, agreedAmount);

            offer.Accept();

            // 2. رفض بقية العروض المعلّقة تلقائياً
            var otherOffers = await unitOfWork.Repository<Offer>().FindAsync(
                o => o.OrderId == offer.OrderId && o.Id != offer.Id && o.Status == OfferStatus.Pending,
                cts);

            foreach (var other in otherOffers)
                other.Reject();

            await unitOfWork.Repository<OrderStatusHistory>().AddAsync(
                new OrderStatusHistory
                {
                    Status = OrderStatus.OfferAccepted,
                    Notes = $"تم قبول العرض #{offer.Id} بقيمة اتفاق {agreedAmount:0.00}",
                    CreatedAt = SystemClock.UtcNow,
                    UserId = order.UserId,
                    PerformedByType = UserType.Customer,
                    OrderId = order.Id
                },
                cts);

            try
            {
                await unitOfWork.CompleteAsync(cts);
            }
            catch (DbUpdateConcurrencyException)
            {
                // طلب آخر عدّل نفس الطلب في نفس اللحظة (مثلاً قبول عرض منافس).
                throw new ConflictException(
                    "تم تعديل الطلب من عملية أخرى أثناء قبول العرض. أعد تحميل الطلب ثم حاول مرة أخرى.");
            }
        }
    }
}
