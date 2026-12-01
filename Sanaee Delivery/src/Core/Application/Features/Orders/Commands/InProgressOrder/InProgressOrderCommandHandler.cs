using Core.Domain.Time;


using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Orders.Commands.InProgressOrder
{
    public sealed class InProgressOrderCommandHandler(IUnitOfWork unitOfWork) : IRequestHandler<InProgressOrderCommand>
    {
        public async Task Handle(InProgressOrderCommand request, CancellationToken cts)
        {
            var order =
                await unitOfWork.Repository<Order>().GetByIdAsync(request.OrderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), request.OrderId);

            // بدء العمل فعل يقوم به المزوّد، وليس صاحب الطلب.
            var providerActor = await OrderActorResolver.ResolveProviderAsync(unitOfWork, order, cts);
            var (actorId, actorRole) = OrderActorResolver.PickActor(
                request.ActorId,
                request.ActorRole,
                providerActor.ActorId,
                providerActor.ActorRole);

            order.StartWork();

            var orderStatusHistory = new OrderStatusHistory
            {
                Status = order.Status,
                CreatedAt = SystemClock.UtcNow,
                UserId = actorId,
                PerformedByType = actorRole,
                OrderId = request.OrderId,
            };

            await unitOfWork.Repository<OrderStatusHistory>().AddAsync(orderStatusHistory, cts);

            await unitOfWork.CompleteAsync(cts);
        }
    }
}
