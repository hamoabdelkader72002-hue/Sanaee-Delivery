using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.Addresses.Commands.DeleteAddress
{
    public sealed class DeleteAddressCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser)
        : IRequestHandler<DeleteAddressCommand>
    {
        public async Task Handle(DeleteAddressCommand request, CancellationToken cts)
        {
            // 1. جلب العنوان المراد حذفه من قاعدة البيانات
            var address = await unitOfWork.Repository<Address>().GetByIdAsync(request.AddressId, cts);

            // 2. التحقق من وجود العنصر
            if (address == null || address.UserId != currentUser.GetRequiredUserId())
            {
                throw new NotFoundException(nameof(Address), request.AddressId);
            }

            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                // 3. إذا كان العنوان هو الافتراضي، نفكّ العلم عنه ونحفظ أولًا
                // لتجنب تعارض الفهرس الفريد UX_Addresses_UserId_Default.
                if (address.IsDefault)
                {
                    address.IsDefault = false;
                    await unitOfWork.CompleteAsync(ct);

                    var replacement = await unitOfWork.Repository<Address>()
                        .GetQueryable()
                        .Where(a => a.UserId == address.UserId && a.AddressId != address.AddressId)
                        .OrderBy(a => a.AddressId)
                        .FirstOrDefaultAsync(ct);

                    if (replacement is not null)
                        replacement.IsDefault = true;
                }

                // 4. تطبيق الحذف والحفظ عبر الـ UnitOfWork
                unitOfWork.Repository<Address>().Delete(address);
                await unitOfWork.CompleteAsync(ct);
            }, cts);
        }
    }
}
