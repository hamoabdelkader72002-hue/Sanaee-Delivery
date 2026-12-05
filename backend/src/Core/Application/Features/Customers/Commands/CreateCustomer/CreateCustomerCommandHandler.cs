using Core.Domain.Time;
using AutoMapper;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Models;
using Core.Application.Common.Utilities;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Contracts.Security;

namespace Core.Application.Features.Customers.Commands.CreateCustomer
{
    public sealed class CreateCustomerCommandHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IOtpService otpService,
        IPasswordHasher hasher,
        IEncryptionService encrypter,
        IBlindIndexService blindIndexer) : IRequestHandler<CreateCustomerCommand, int>
    {
        public async Task<int> Handle(CreateCustomerCommand request, CancellationToken cts)
        {
            var normalizedPhone = PhoneNumberNormalizer.NormalizeOrThrow(request.PhoneNumber);

            var normalizedPhoneHash = blindIndexer.Compute(normalizedPhone);

            var phoneAlreadyExists = await unitOfWork.Repository<UserPhone>()
                .GetQueryable()
                .AnyAsync(p => p.PhoneNumberHash == normalizedPhoneHash, cts);

            if (phoneAlreadyExists)
                throw new ConflictException(
                    ErrorMessages.PhoneAlreadyExists,
                    ErrorCodes.PhoneAlreadyExists);

            var normalizedEmail = request.Email.Trim().ToLowerInvariant();

            var emailAlreadyExists = await unitOfWork.Repository<User>()
                .GetQueryable()
                .AnyAsync(u => u.Email == normalizedEmail, cts);

            if (emailAlreadyExists)
                throw new ConflictException(
                    ErrorMessages.EmailAlreadyExists,
                    ErrorCodes.EmailAlreadyExists);

            otpService.Verify(
                normalizedPhone,
                request.OtpCode,
                OtpPurpose.Registration);

            var user = new User
            {
                FirstName = request.FirstName,
                LastName = request.LastName,
                Email = request.Email.Trim(),
                HashedPassword = hasher.Hash(request.Password),
                Type = UserType.Customer,
                IsDeleted = false,
                DeletedAt = null,
                CreatedAt = SystemClock.UtcNow,
                AverageRating = 0,
                TotalReviewCount = 0,

                // تم التحقق من الهاتف بالـ OTP قبل الوصول إلى هنا.
                IsActive = true,

                // المحفظة تُنشأ مع المستخدم في نفس المعاملة.
                Wallet = new Wallet()
            };

            var phone = new UserPhone
            {
                EncryptedPhoneNumber = encrypter.Encrypt(normalizedPhone),
                PhoneNumberHash = normalizedPhoneHash,
                PhoneNumberLast4 = normalizedPhone[^4..],
                UserId = user.UserId,
                IsDefault = true
            };

            user.Phones.Add(phone);

            if (request.Address is not null)
            {
                var addressEntity = mapper.Map<Address>(request.Address);

                addressEntity.IsDefault = true;

                user.Addresses.Add(addressEntity);
            }

            int userId;

            try
            {
                userId = await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    await unitOfWork.Repository<User>().AddAsync(user, ct);
                    await unitOfWork.CompleteAsync(ct);

                    return user.UserId;
                }, cts);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
            {
                throw new ConflictException(
                    ErrorMessages.PhoneOrEmailAlreadyExists,
                    ErrorCodes.PhoneOrEmailAlreadyExists);
            }

            // الرمز يُستهلك فقط بعد نجاح حفظ المستخدم والمحفظة.
            otpService.Consume(normalizedPhone, OtpPurpose.Registration);

            return userId;
        }
    }
}
