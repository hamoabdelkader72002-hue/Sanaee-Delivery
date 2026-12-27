using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Models;
using Core.Application.Common.Utilities;
using Microsoft.EntityFrameworkCore;
using Core.Domain.Entities;
using MediatR;
using Core.Application.Common.Contracts.Security;
using Application.Common.Contracts;

namespace Core.Application.Features.UserPhones.Commands.VerifyPhoneOtp
{
    public sealed class VerifyPhoneOtpCommandHandler(
        IOtpService otpService,
        IUnitOfWork unitOfWork,
        IBlindIndexService blindIndexer,
        IEncryptionService encryptor,
        ICurrentUserService currentUser) : IRequestHandler<VerifyPhoneOtpCommand>
    {
        public async Task Handle(VerifyPhoneOtpCommand request, CancellationToken cts)
        {
            int userId = currentUser.GetRequiredUserId();

            var normalizedPhone = PhoneNumberNormalizer.NormalizeOrThrow(request.PhoneNumber);
            var normalizedPhoneHash = blindIndexer.Compute(normalizedPhone);

            otpService.Verify(
                normalizedPhone,
                request.Code,
                OtpPurpose.PhoneVerification);

            var phoneRepo = unitOfWork.Repository<UserPhone>();

            var existingPhoneInSystem = await phoneRepo
                .GetQueryable()
                .FirstOrDefaultAsync(up => up.PhoneNumberHash == normalizedPhoneHash, cts);

            var currentPhone = await phoneRepo
                .GetQueryable()
                .FirstOrDefaultAsync(up => up.UserId == userId && up.PhoneNumberHash == normalizedPhoneHash, cts);

            try
            {
                // الحذف ثم الإضافة داخل معاملة واحدة، حتى لا يرفض القيد الفريد
                // نقل الرقم من مستخدم قديم إلى مالكه الجديد بعد التحقق من OTP.
                await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    if (existingPhoneInSystem is not null &&
                        existingPhoneInSystem.UserId != userId)
                    {
                        phoneRepo.Delete(existingPhoneInSystem);
                        await unitOfWork.CompleteAsync(ct);
                    }

                    if (currentPhone is null)
                    {
                        var newPhone = new UserPhone
                        {
                            UserId = userId,
                            EncryptedPhoneNumber = encryptor.Encrypt(normalizedPhone),
                            PhoneNumberHash = normalizedPhoneHash,
                            PhoneNumberLast4 = normalizedPhone[^4..],

                        };

                        await phoneRepo.AddAsync(newPhone, ct);
                        await unitOfWork.CompleteAsync(ct);
                    }
                }, cts);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
            {
                throw new ConflictException("رقم الهاتف مسجل بالفعل لمستخدم آخر.");
            }

            // لا نستهلك الرمز إلا بعد نجاح حفظ رقم الهاتف.
            otpService.Consume(normalizedPhone, OtpPurpose.PhoneVerification);
        }
    }
}
