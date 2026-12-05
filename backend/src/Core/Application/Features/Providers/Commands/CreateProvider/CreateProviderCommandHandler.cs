using Core.Domain.Time;
using Core.Application.Common.Contracts;
using Core.Application.Common.Contracts.Persistence;
using Core.Application.Common.Errors;
using Core.Application.Common.Exceptions;
using Core.Application.Common.Models;
using Core.Application.Common.Services;
using Core.Application.Common.Utilities;
using Core.Application.Resources;
using Core.Domain.Entities;
using Core.Domain.Enums;
using AutoMapper;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Core.Application.Common.Contracts.Security;
using System.Security.Cryptography;

namespace Core.Application.Features.Providers.Commands.CreateProvider
{
    public sealed class CreateProviderCommandHandler(
        IUnitOfWork unitOfWork,
        IMapper mapper,
        IOtpService otpService,
        IPasswordHasher hasher,
        IEncryptionService encrypter,
        IBlindIndexService blindIndexer) : IRequestHandler<CreateProviderCommand, int>
    {
        public async Task<int> Handle(CreateProviderCommand request, CancellationToken cts)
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
                .AnyAsync(u => u.Email.ToLower() == normalizedEmail, cts);

            if (emailAlreadyExists)
                throw new ConflictException(
                    ErrorMessages.EmailAlreadyExists,
                    ErrorCodes.EmailAlreadyExists);

            if (request.ProviderDocuments is not null &&
                request.ProviderDocuments
                    .GroupBy(d => d.Type)
                    .Any(group => group.Count() > 1))
            {
                throw new ConflictException("لا يمكن إرسال أكثر من مستند من نفس النوع.");
            }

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
                Type = UserType.Provider,
                IsDeleted = false,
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

            string InputNationalNumber = request.NationalNumber.Trim();

            var provider = new Provider
            {
                EncryptedNationalNumber = encrypter.Encrypt(InputNationalNumber),
                NationalNumberHash = blindIndexer.Compute(InputNationalNumber),
                NationalNumberLast4 = InputNationalNumber.Length >= 4 ? InputNationalNumber[^4..] : InputNationalNumber,
                IsAvailable = false,
                User = user,
            };

            if (request.ProviderCategories is not null && request.ProviderCategories.Count != 0)
            {
                var categories = mapper.Map<IReadOnlyList<ProviderCategory>>(request.ProviderCategories);

                foreach (var category in categories)
                {
                    provider.ProviderCategories.Add(category);
                }
            }

            if (request.ProviderDocuments is not null && request.ProviderDocuments.Count != 0)
            {
                foreach (var dto in request.ProviderDocuments)
                {
                    // الحالة تُضبط داخل المُنشئ على Pending (خاصية الحالة للقراءة فقط)
                    var document = ProviderDocument.Create(dto.Type, dto.DocumentUrl, provider.ProviderId);
                    provider.ProviderDocuments.Add(document);
                }
            }

            // الحالة الابتدائية مشتقّة من المستندات: إذا لم تكتمل المستندات المطلوبة
            // يكون الطلب «مطلوب إجراء» بدل أن يظهر «قيد المراجعة» رغم نقص المستندات.
            var history = ProviderApplicationWorkflowService.CreateInitialHistory(provider, user);

            provider.ApplicationHistories.Add(history);

            int providerId;

            try
            {
                providerId = await unitOfWork.ExecuteInTransactionAsync(async ct =>
                {
                    await unitOfWork.Repository<Provider>().AddAsync(provider, ct);
                    await unitOfWork.CompleteAsync(ct);

                    return provider.ProviderId;
                }, cts);
            }
            catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
            {
                throw new ConflictException(
                    ErrorMessages.ProviderRegistrationData,
                    ErrorCodes.ProviderRegistrationDataConflict);
            }

            // الرمز يُستهلك فقط بعد نجاح حفظ المستخدم والمحفظة وبيانات المزوّد.
            otpService.Consume(normalizedPhone, OtpPurpose.Registration);

            return providerId;
        }
    }
}
