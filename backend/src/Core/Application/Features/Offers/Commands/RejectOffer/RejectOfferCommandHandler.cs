using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using MediatR;

namespace Core.Application.Features.Offers.Commands.RejectOffer
{
    public sealed class RejectOfferCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser) : IRequestHandler<RejectOfferCommand>
    {
        public async Task Handle(RejectOfferCommand request, CancellationToken cts)
        {
            var offer = await unitOfWork.Repository<Offer>().GetByIdAsync(request.OfferId, cts);

            if (offer is null)
                throw new NotFoundException(nameof(Offer), request.OfferId);

            var order = await unitOfWork.Repository<Order>().GetByIdAsync(offer.OrderId, cts);

            if (order is null)
                throw new NotFoundException(nameof(Order), offer.OrderId);

            // الرفض من حق العميل صاحب الطلب فقط
            OwnershipGuard.EnsureOwner(currentUser, order.UserId, nameof(Offer), request.OfferId);

            offer.Reject();

            await unitOfWork.CompleteAsync(cts);
        }
    }
}