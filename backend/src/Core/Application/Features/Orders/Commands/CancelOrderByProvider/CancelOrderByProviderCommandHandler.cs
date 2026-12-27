using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Time;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Orders.Commands.CancelOrderByProvider
{
    public sealed class CancelOrderByProviderCommandHandler(
        IUnitOfWork unitOfWork,
        OrderRefundService refundService,
        ICurrentUserService currentUser
    ) : IRequestHandler<CancelOrderByProviderCommand>
    {
        public async Task Handle(CancelOrderByProviderCommand request, CancellationToken cts)
        {
            var provider = await unitOfWork.Repository<Provider>()
                .GetQueryable()
                .FirstOrDefaultAsync(p => p.UserId == currentUser.GetRequiredUserId(), cts)
                ?? throw new ForbiddenAccessException("هذا الحساب ليس مزوّدًا.");

            var order =
                await unitOfWork.Repository<Order>().GetByIdAsync(request.OrderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            // هل العرض المقبول يخص هذا المزوّد؟
            var acceptedOffer = order.Offer
                ?? (order.AcceptedOfferId is int id
                    ? await unitOfWork.Repository<Offer>().GetByIdAsync(id, cts)
                    : null);

            if (acceptedOffer is null || acceptedOffer.ProviderId != provider.ProviderId)
                throw new NotFoundException(nameof(Order), request.OrderId);

            OwnershipGuard.EnsureOwner(currentUser, acceptedOffer.Provider.UserId, nameof(Order), order.Id);
            OwnershipGuard.EnsureRole(currentUser, Domain.Enums.UserType.Provider);

            // CancelByProvider يعتمد على العرض المقبول لمعرفة المزوّد.
            var providerActor = await OrderActorResolver.ResolveProviderAsync(unitOfWork, order, cts);
            var (actorId, actorRole) = OrderActorResolver.PickActor(
                currentUser.GetRequiredUserId(),
                UserType.Provider,
                providerActor.ActorId,
                providerActor.ActorRole);

            order.CancelByProvider(request.ReasonId);

            // إلغاء المزوّد يسترد للعميل أي مبالغ مدفوعة، ويسحب حصة المزوّد من محفظته.
            await refundService.RefundOrderPaymentsAsync(
                order,
                performedByUserId: actorId,
                isSelfAction: false,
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

        private static string BuildReason(string? notes)
            => string.IsNullOrWhiteSpace(notes)
                ? "إلغاء الطلب بواسطة المزوّد"
                : $"إلغاء الطلب بواسطة المزوّد — {notes.Trim()}";
    }
}
