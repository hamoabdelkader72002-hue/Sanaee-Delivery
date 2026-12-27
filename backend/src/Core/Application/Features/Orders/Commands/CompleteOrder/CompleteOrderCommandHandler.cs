using Core.Domain.Time;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using Core.Domain.Exceptions;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Application.Common.Contracts;

namespace Core.Application.Features.Orders.Commands.CompleteOrder
{
    public sealed class CompleteOrderCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser) : IRequestHandler<CompleteOrderCommand>
    {
        public async Task Handle(CompleteOrderCommand request, CancellationToken cts)
        {
            var order = await unitOfWork.Repository<Order>().GetByIdAsync(request.OrderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            var hasPendingAmendment = await unitOfWork.Repository<OrderAmendment>().GetQueryable()
                .AnyAsync(a => a.OrderId == order.Id && a.Status == AmendmentStatus.Pending, cts);

            if (hasPendingAmendment)
                throw new DomainException("لا يمكن إتمام الطلب قبل البت في طلب التعديل المعلّق.");

            var isPaid = await unitOfWork.Repository<Payment>().GetQueryable()
                .AnyAsync(p => p.OrderId == order.Id &&
                               p.Type == PaymentType.OrderPayment &&
                               p.Status == PaymentStatus.Success, cts);

            if (!isPaid)
                throw new DomainException("لا يمكن إتمام الطلب قبل سداد قيمة الطلب. يُرجى من العميل إتمام الدفع أولًا.");

            var providerActor = await OrderActorResolver.ResolveProviderAsync(unitOfWork, order, cts);

            if (providerActor.ActorId != currentUser.GetRequiredUserId())
                throw new ForbiddenAccessException("لا تملك صلاحية تنفيذ هذه العملية على هذا الطلب.");

            order.Complete();

            var orderStatusHistory = new OrderStatusHistory
            {
                Status = order.Status,
                CreatedAt = SystemClock.UtcNow,
                UserId = providerActor.ActorId,
                PerformedByType = UserType.Provider,
                OrderId = request.OrderId,
            };

            await unitOfWork.Repository<OrderStatusHistory>().AddAsync(orderStatusHistory, cts);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}