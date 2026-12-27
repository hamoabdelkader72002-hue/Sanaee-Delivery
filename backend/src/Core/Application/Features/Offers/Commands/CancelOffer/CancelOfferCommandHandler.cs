using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Services;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Offers.Commands.CancelOffer
{
    public sealed class CancelOfferCommandHandler(
        IUnitOfWork unitOfWork,
        ICurrentUserService currentUser) : IRequestHandler<CancelOfferCommand>
    {
        public async Task Handle(CancelOfferCommand request, CancellationToken cts)
        {
            var offer = await unitOfWork.Repository<Offer>()
                .GetQueryable()
                .Include(o => o.Provider)
                .FirstOrDefaultAsync(o => o.Id == request.OfferId, cts);

            if (offer is null)
                throw new NotFoundException(nameof(Offer), request.OfferId);

            // الإلغاء من حق المزوّد صاحب العرض فقط
            OwnershipGuard.EnsureOwner(currentUser, offer.Provider.UserId, nameof(Offer), request.OfferId);

            offer.Cancel();

            await unitOfWork.CompleteAsync(cts);
        }
    }
}