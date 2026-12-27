using Core.Domain.Time;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Application.Common.Contracts;

namespace Core.Application.Features.Orders.Commands.InProgressOrder
{
    public sealed class InProgressOrderCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser) : IRequestHandler<InProgressOrderCommand>
    {
        public async Task Handle(InProgressOrderCommand request, CancellationToken cts)
        {
            var order = await unitOfWork.Repository<Order>().GetByIdAsync(request.OrderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            // تحديد المزوّد صاحب العرض المقبول، ثم التأكد أنه المستخدم الحالي
            var providerActor = await OrderActorResolver.ResolveProviderAsync(unitOfWork, order, cts);

            if (providerActor.ActorId != currentUser.GetRequiredUserId())
                throw new ForbiddenAccessException("لا تملك صلاحية تنفيذ هذه العملية على هذا الطلب.");

            order.StartWork();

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