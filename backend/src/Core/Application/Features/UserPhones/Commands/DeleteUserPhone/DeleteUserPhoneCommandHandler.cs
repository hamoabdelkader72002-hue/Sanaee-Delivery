using Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Domain.Entities;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace Core.Application.Features.UserPhones.Commands.DeleteUserPhone
{
    public sealed class DeleteUserPhoneCommandHandler(IUnitOfWork unitOfWork, ICurrentUserService currentUser) : IRequestHandler<DeleteUserPhoneCommand>
    {
        public async Task Handle(DeleteUserPhoneCommand request, CancellationToken cts)
        {
            var phone = await unitOfWork.Repository<UserPhone>().GetByIdAsync(request.PhoneId, cts);

            if (phone is null)
                throw new NotFoundException(nameof(UserPhone), request.PhoneId);

            if (phone is null || phone.UserId != currentUser.GetRequiredUserId())
                throw new NotFoundException(nameof(UserPhone), request.PhoneId);

            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                // لا نترك المستخدم بلا هاتف افتراضي إذا كان المحذوف هو الافتراضي.
                // نفكّ العلم ونحفظ أولًا لتجنب تعارض الفهرس الفريد UX_UserPhones_UserId_Default.
                if (phone.IsDefault)
                {
                    phone.IsDefault = false;
                    await unitOfWork.CompleteAsync(ct);

                    var replacement = await unitOfWork.Repository<UserPhone>()
                        .GetQueryable()
                        .Where(p => p.UserId == phone.UserId && p.PhoneId != phone.PhoneId)
                        .OrderBy(p => p.PhoneId)
                        .FirstOrDefaultAsync(ct);

                    if (replacement is not null)
                        replacement.IsDefault = true;
                }

                unitOfWork.Repository<UserPhone>().Delete(phone);
                await unitOfWork.CompleteAsync(ct);
            }, cts);
        }
    }
}
